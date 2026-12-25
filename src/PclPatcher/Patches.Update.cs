namespace PclPatcher;

internal static partial class Program
{
    // ---------------------------------------------------------------------
    // Default step: force the self-updater onto the full-package branch.
    //
    // PCL builds its incremental-patch URL from the *local* exe:
    //   patches/{build_type} {version} {pcl_md5}.patch
    // A patched exe has a different MD5, so that URL 404s and the launcher
    // reports "未找到更新包 / 不是官方版本". The full package in
    // ServerConfig.Update.Release.DownloadUrls has no hash in its path, so
    // routing the update gateway to DownloadUrls keeps auto-update working
    // (it overwrites the patched exe with the official one, as expected).
    //
    // Shape being changed (inside the update task lambda):
    //   ldsfld   ModSecret::UpdateMark
    //   ldstr    "Empty"
    //   [ldc.i4.0]
    //   call     StringExtensions::StartsWithF   ; leaves bool on stack
    //   brfalse  -> DownloadUrls block
    //
    // Replaced with:
    //   pop                                      ; drop the bool
    //   br       -> DownloadUrls block
    //
    // The "pop" is mandatory: brfalse consumes the bool, plain br does not, and
    // a branch reaching the join point with a non-empty stack makes the method
    // fail JIT with InvalidProgramException.
    // ---------------------------------------------------------------------
    private static (MethodDef Method, Instruction Branch) FindUpdateRoute(ModuleDef module, bool allowPatched)
    {
        foreach (var type in module.GetTypes())
        {
            foreach (var method in type.Methods)
            {
                if (!method.HasBody) continue;
                var ins = method.Body.Instructions;
                for (var i = 0; i + 4 < ins.Count; i++)
                {
                    if (ins[i].OpCode != OpCodes.Ldsfld) continue;
                    if (ins[i].Operand is not IField fld || fld.Name != "UpdateMark") continue;
                    if (ins[i + 1].OpCode != OpCodes.Ldstr) continue;
                    if (ins[i + 1].Operand is not string mark || mark != "Empty") continue;

                    var j = i + 2;
                    if (ins[j].OpCode == OpCodes.Ldc_I4_0) j++;   // ignoreCase argument
                    if (j + 1 >= ins.Count) continue;
                    if (ins[j].OpCode != OpCodes.Call && ins[j].OpCode != OpCodes.Callvirt) continue;
                    if (ins[j].Operand is not IMethod callee || callee.Name != "StartsWithF") continue;

                    // Patched shape: call; pop; br
                    if (j + 2 < ins.Count && ins[j + 1].OpCode == OpCodes.Pop && IsBranch(ins[j + 2]))
                    {
                        if (allowPatched) return (method, ins[j + 2]);
                        continue;
                    }

                    if (!IsBranch(ins[j + 1])) continue;
                    var branch = ins[j + 1];
                    if (branch.OpCode != OpCodes.Brfalse_S && branch.OpCode != OpCodes.Brfalse) continue;
                    return (method, branch);
                }
            }
        }

        throw new InvalidOperationException("UpdateMark/StartsWithF branch not found");
    }

    private static bool IsBranch(Instruction ins) =>
        ins.OpCode == OpCodes.Br || ins.OpCode == OpCodes.Br_S ||
        ins.OpCode == OpCodes.Brfalse || ins.OpCode == OpCodes.Brfalse_S;

    // ---------------------------------------------------------------------
    // 2.99.2.0 rewrote DownloadLatestPCL. UpdateMark is gone; the method now
    // first tries each PatchUrls delta (URL contains the local exe MD5), then
    // falls back to DownloadUrls ("Update.zip" + "增量更新不可用，使用完整包进行更新").
    // A patched exe has a different MD5, so the delta attempt can only 404.
    //
    // Inside the PatchUrls enumerator loop the compiler emitted:
    //   ldloc.s  V_24               ; current JToken
    //   stloc.s  V_24
    //   ldloc.s  V_10               ; baseline version text (null => skip)
    //   brtrue.s next
    //   leave.s  fullPackageBlock   ; <-- already jumps to DownloadUrls setup
    //
    // Replace the version load with ldnull. The existing brtrue then consumes
    // that null and falls straight into its own leave to the full-package
    // block. No branch or exception-handler boundary moves, and the stack is
    // empty both before the load and after the branch: delta patching is
    // unreachable while the compiler's own control flow stays intact.
    // ---------------------------------------------------------------------
    private enum FullPackageRouteKind
    {
        LatestOriginal,
        LatestPatched
    }

    private sealed record FullPackageRoute(MethodDef Method, Instruction Site, Instruction Target,
        FullPackageRouteKind Kind);

    private static FullPackageRoute? FindLatestFullPackageRoute(ModuleDef module)
    {
        var secret = module.Find("PCL.ModSecret", false);
        var method = secret?.Methods.FirstOrDefault(m => m.Name == "DownloadLatestPCL");
        if (method?.Body is null) return null;
        var ins = method.Body.Instructions;

        var patchUrls = -1;
        for (var i = 0; i < ins.Count; i++)
        {
            if (ins[i].OpCode == OpCodes.Ldstr && ins[i].Operand is string s && s == "PatchUrls")
            {
                patchUrls = i;
                break;
            }
        }
        if (patchUrls < 0) return null;

        // The fallback block starts by concatenating the temp folder with
        // "Update.zip", then reads DownloadUrls from the server config.
        var fullBlock = -1;
        for (var i = patchUrls; i < ins.Count; i++)
        {
            if (ins[i].OpCode == OpCodes.Ldstr && ins[i].Operand is string s && s == "Update.zip")
            {
                // The preceding ldloc is the block entry; the leave targets it.
                if (i > 0 && ins[i - 1].OpCode.Code is Code.Ldloc or Code.Ldloc_S or Code.Ldloc_0 or Code.Ldloc_1 or Code.Ldloc_2 or Code.Ldloc_3)
                    fullBlock = i - 1;
                break;
            }
        }
        if (fullBlock <= patchUrls) return null;
        var hasDownloadUrls = false;
        for (var i = fullBlock; i < Math.Min(fullBlock + 30, ins.Count); i++)
            if (ins[i].OpCode == OpCodes.Ldstr && ins[i].Operand is string s && s == "DownloadUrls")
                hasDownloadUrls = true;
        if (!hasDownloadUrls) return null;

        // The original shape is ldloc + brtrue + leave-to-fullBlock; after our
        // patch the first instruction is ldnull instead of ldloc.
        for (var i = patchUrls; i + 2 < fullBlock; i++)
        {
            if (ins[i + 1].OpCode.Code is not (Code.Brtrue or Code.Brtrue_S)) continue;
            if (ins[i + 2].OpCode.Code is not (Code.Leave or Code.Leave_S)) continue;
            if (!ReferenceEquals(ins[i + 2].Operand, ins[fullBlock])) continue;
            if (ins[i].OpCode == OpCodes.Ldnull)
                return new FullPackageRoute(method, ins[i], ins[fullBlock], FullPackageRouteKind.LatestPatched);
            if (ins[i].OpCode.Code is not (Code.Ldloc or Code.Ldloc_S or Code.Ldloc_0 or Code.Ldloc_1 or Code.Ldloc_2 or Code.Ldloc_3))
                continue;
            return new FullPackageRoute(method, ins[i], ins[fullBlock], FullPackageRouteKind.LatestOriginal);
        }
        return null;
    }

    private static bool TargetsDownloadUrls(Instruction branch, CilBody body)
    {
        if (branch.Operand is not Instruction target) return false;
        var ins = body.Instructions;
        var index = ins.IndexOf(target);
        if (index < 0) return false;

        for (var k = index; k < ins.Count && k < index + 3; k++)
            if (ins[k].Operand is string s && s == "DownloadUrls") return true;
        return false;
    }

    private static int PatchForceFullPackage(ModuleDef module)
    {
        var latest = FindLatestFullPackageRoute(module);
        if (latest is not null)
        {
            if (latest.Kind == FullPackageRouteKind.LatestPatched) return 0;
            var site = latest.Site;
            // Mutate in place so any branch that targeted this instruction keeps
            // its reference. The following brtrue consumes the pushed null and
            // takes the compiler's existing leave to the full-package block.
            site.OpCode = OpCodes.Ldnull;
            site.Operand = null;
            SetMaxStack(latest.Method.Body);
            return 1;
        }

        var (method, branch) = FindUpdateRoute(module, allowPatched: false);
        var body = method.Body;
        var index = body.Instructions.IndexOf(branch);
        if (index < 0) throw new InvalidOperationException("branch instruction not in body");

        body.Instructions.Insert(index, OpCodes.Pop.ToInstruction());
        branch.OpCode = OpCodes.Br;
        return 1;
    }

    private static void VerifyForceFullPackage(ModuleDef module)
    {
        var latest = FindLatestFullPackageRoute(module);
        if (latest is not null)
        {
            if (latest.Kind != FullPackageRouteKind.LatestPatched ||
                latest.Site.OpCode != OpCodes.Ldnull || latest.Site.Operand is not null)
                throw new InvalidOperationException("DownloadLatestPCL still enters the delta-patch loop");
            return;
        }

        var (method, branch) = FindUpdateRoute(module, allowPatched: true);
        if (branch.OpCode != OpCodes.Br && branch.OpCode != OpCodes.Br_S)
            throw new InvalidOperationException("update route is still conditional");

        var body = method.Body;
        var index = body.Instructions.IndexOf(branch);
        if (index <= 0 || body.Instructions[index - 1].OpCode != OpCodes.Pop)
            throw new InvalidOperationException("missing pop before the unconditional branch");

        if (!TargetsDownloadUrls(branch, body))
            throw new InvalidOperationException("update route does not target the DownloadUrls block");
    }
}
