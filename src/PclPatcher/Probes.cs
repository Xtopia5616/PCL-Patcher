namespace PclPatcher;

internal static partial class Program
{
    // ---------------------------------------------------------------------
    // Capability probes: never mutate; decide whether a step is applicable.
    // ---------------------------------------------------------------------

    /// <summary>
    /// Machine readable per-step report used by the GUI when a file is selected:
    /// every step of the current option set with its Probe state, without
    /// touching the file. Unlike <c>--adopt</c> it needs no profile match, so an
    /// unlisted build still shows which steps are applicable. The same run also
    /// reports the build identity (hash, channel, match, closest) because loading
    /// the module is the expensive part and the GUI needs both answers.
    /// </summary>
    private static int ReportProbes(string source, bool includeLink, bool noUpdate)
    {
        if (!File.Exists(source)) throw new FileNotFoundException("source not found", source);

        var version = FileVersionInfo.GetVersionInfo(source).FileVersion ?? "<unknown>";
        var hash = Sha256(source);
        var channel = DetectChannel(source, version);

        using var module = ModuleDefMD.Load(source);
        var profile = Profiles.FirstOrDefault(p => p.Sha256 == hash);
        var match = profile is not null ? "exact" : "unknown";
        var matchedProfile = profile;
        PclProfile? structural = null;
        ClosestMatch? closest = null;

        if (profile is null)
        {
            structural = MatchByFingerprints(module, channel, out closest, quiet: true);
            if (structural is not null)
            {
                match = "structural";
                matchedProfile = structural;
            }
            else if (closest is not null && closest.Matched == 0)
            {
                closest = null;
            }
        }

        // A patched copy carries this tool's IL shapes and a .bak that may still
        // be a known build; identifying it as "patched" keeps the GUI from
        // offering a mismatch dialog for a file that is simply already done.
        if (profile is null && structural is null && LooksPatched(module))
        {
            var backup = source + BackupSuffix;
            if (File.Exists(backup))
            {
                var backupProfile = Profiles.FirstOrDefault(p => p.Sha256 == Sha256(backup));
                if (backupProfile is not null)
                {
                    match = "patched";
                    matchedProfile = backupProfile;
                }
            }
        }

        Console.WriteLine("probe\t2");
        Console.WriteLine($"version\t{version}");
        Console.WriteLine($"sha256\t{hash}");
        Console.WriteLine($"channel\t{matchedProfile?.Channel ?? channel}");
        Console.WriteLine($"match\t{match}");
        Console.WriteLine($"profile\t{matchedProfile?.Label ?? string.Empty}");
        Console.WriteLine(
            $"closest\t{closest?.Profile.Label ?? string.Empty}\t" +
            $"{(closest is null ? string.Empty : closest.Matched + "/" + closest.Total)}");
        foreach (var step in BuildPlan(noUpdate, includeLink))
        {
            string state;
            string reason;
            try
            {
                var probe = step.Probe(module);
                (state, reason) = probe.State switch
                {
                    PatchState.Ready => ("ready", probe.Reason),
                    PatchState.AlreadyPatched => ("already", probe.Reason),
                    _ => ("missing", probe.Reason)
                };
            }
            catch (Exception ex)
            {
                state = "error";
                reason = ex.Message;
            }

            Console.WriteLine($"patch\t{step.Name}\t{state}\t{reason}");
        }
        return 0;
    }

    /// <summary>
    /// True only when several independent download patches are positively
    /// present. Earlier versions OR-ed this out of the three required probes,
    /// but an unmodified executable can already be in the "patched" shape for
    /// individual probes (2.99.2.0 removed the ctor hiding entirely and keeps
    /// the real loader in an else branch), which made every updated original
    /// look like a patch product next to its stale .bak. ModifyCard and
    /// ModpackInstall are never already visible/unrestricted in an official
    /// build, and LoaderInit must first lose its closed-download placeholder.
    /// </summary>
    private static bool LooksPatched(ModuleDef module)
    {
        try
        {
            return ProbeModifyCard(module).State == PatchState.AlreadyPatched
                   && ProbeLoaderInit(module).State == PatchState.AlreadyPatched
                   && ProbeModpackInstall(module).State == PatchState.AlreadyPatched;
        }
        catch (Exception)
        {
            // Missing types/methods mean "not a patched copy of a known build".
            return false;
        }
    }

    private static ProbeResult ProbeDownloadLeftCtor(ModuleDef module)
    {
        var ctor = FindMethod(FindType(module, "PCL.PageDownloadLeft"), ".ctor");
        var body = ctor.Body ?? throw new InvalidOperationException("ctor has no body");
        var count = CountCallPattern(body, "get_ItemInstall", "set_Visibility", Code.Ldc_I4_2)
                    + CountCallPattern(body, "get_LabResource", "set_Visibility", Code.Ldc_I4_2)
                    + CountCallPattern(body, "get_ItemMod", "set_Checked", Code.Ldc_I4_1)
                    + CountPageIdPattern(body);

        if (count == 4) return new(PatchState.Ready, "4 hide statements");
        if (count == 0) return new(PatchState.AlreadyPatched, "no hide statements");
        return new(PatchState.Missing, $"found {count}/4 hide statements");
    }

    /// <summary>
    /// One assignment to <c>PageDownloadModify.CardMinecraft.Visibility</c>.
    /// 2.99.0.x wrote the constant directly after the getter. 2.99.2.0 gates it
    /// on <c>HasDeveloperKey</c>, so a short conditional expression sits between
    /// the getter and the setter; both arms still leave a Visibility constant.
    /// </summary>
    private sealed record CardVisibilitySite(MethodDef Method, int GetterIndex, int SetterIndex,
        IReadOnlyList<int> Constants);

    private static List<CardVisibilitySite> FindCardVisibilitySites(ModuleDef module)
    {
        var sites = new List<CardVisibilitySite>();
        foreach (var method in FindType(module, "PCL.PageDownloadModify").Methods.Where(m => m.HasBody))
        {
            var ins = method.Body.Instructions;
            for (var i = 0; i < ins.Count; i++)
            {
                if ((ins[i].OpCode != OpCodes.Call && ins[i].OpCode != OpCodes.Callvirt) ||
                    ins[i].Operand is not IMethod getter || getter.Name != "get_CardMinecraft")
                    continue;

                // The direct form is three instructions; the key-gated form adds
                // a get_HasDeveloperKey call and two short branches.
                var setter = -1;
                for (var j = i + 1; j < Math.Min(i + 12, ins.Count); j++)
                {
                    if ((ins[j].OpCode == OpCodes.Call || ins[j].OpCode == OpCodes.Callvirt) &&
                        ins[j].Operand is IMethod set && set.Name == "set_Visibility")
                    {
                        setter = j;
                        break;
                    }
                }
                if (setter < 0) continue;

                var constants = new List<int>();
                for (var j = i + 1; j < setter; j++)
                {
                    if (ins[j].OpCode == OpCodes.Ldc_I4_0) constants.Add(0);
                    else if (ins[j].OpCode == OpCodes.Ldc_I4_2) constants.Add(2);
                    else if ((ins[j].OpCode == OpCodes.Ldc_I4 || ins[j].OpCode == OpCodes.Ldc_I4_S) &&
                             ins[j].Operand is int value && value is 0 or 2)
                        constants.Add(value);
                }
                sites.Add(new CardVisibilitySite(method, i, setter, constants));
                i = setter;
            }
        }
        return sites;
    }

    private static ProbeResult ProbeModifyCard(ModuleDef module)
    {
        var sites = FindCardVisibilitySites(module);
        if (sites.Count == 0) return new(PatchState.Missing, "CardMinecraft visibility assignment not found");
        if (sites.Count != 1) return new(PatchState.Missing, $"found {sites.Count} CardMinecraft visibility sites");

        var constants = sites[0].Constants;
        if (constants.Count == 0) return new(PatchState.Missing, "CardMinecraft visibility value not recognised");
        if (constants.Contains(2))
        {
            var collapsed = constants.Count(v => v == 2);
            return new(PatchState.Ready,
                collapsed == 1 ? "CardMinecraft Collapsed" : $"CardMinecraft has {collapsed} Collapsed paths");
        }
        return new(PatchState.AlreadyPatched, "CardMinecraft already Visible on every path");
    }

    private static ProbeResult ProbeLoaderInit(ModuleDef module)
    {
        var page = FindType(module, "PCL.PageDownloadInstall");
        var method = FindMethod(page, "LoaderInit");
        var instructions = method.Body.Instructions;

        // 2.99.2.0 stopped compiling the restriction flag away: the method now
        // contains BOTH the closed-download placeholder (then branch) and the
        // real DlClientListLoader (else branch). Merely seeing the real field
        // therefore proves nothing; it is present in the untouched original.
        var hasClosedDownload = instructions.Any(i =>
            i.Operand is string s &&
            (s == "关闭下载" || s.Contains("不再提供 MC 下载功能", StringComparison.Ordinal)));
        if (hasClosedDownload) return new(PatchState.Ready, "closed-download placeholder loader still present");

        var hasRealLoader = instructions.Any(i => i.Operand is IField f && f.Name == "DlClientListLoader");
        if (hasRealLoader) return new(PatchState.AlreadyPatched, "real DlClientListLoader already bound");

        var modDownload = module.Find("PCL.ModDownload", false);
        var hasField = modDownload?.Fields.Any(f => f.IsStatic && f.FieldType.FullName.Contains("DlClientListResult")) == true;
        var hasCallback = page.Methods.Any(m =>
            m.MethodSig is { Params.Count: 1 } &&
            m.MethodSig.Params[0].FullName.Contains("LoaderTask") &&
            m.HasBody &&
            m.Body.Instructions.Any(i => i.Operand is IMethod md && md.Name == "LoadMinecraft_OnFinish"));
        var hasPageLoaderInit = method.Body.Instructions.Any(i => i.Operand is IMethod md && md.Name == "PageLoaderInit");

        if (hasField && hasCallback && hasPageLoaderInit) return new(PatchState.Ready, "real loader anchors found");
        return new(PatchState.Missing, "DlClientListLoader/callback/PageLoaderInit anchor missing");
    }

    private static ProbeResult ProbeExtraUiEntries(ModuleDef module)
    {
        var pending = new List<string>();
        if (!IsUpdatePromptPatched(module)) pending.Add("update prompt");
        if (!IsModDisabledPatched(module)) pending.Add("mod-disabled button");
        if (!IsLaunchEmptyStatePatched(module)) pending.Add("launch empty state");
        var detailState = InspectResourceDetailInstall(module, out var detailReason);
        if (detailState == ResourceDetailInstallState.Missing) pending.Add("resource detail install");
        else if (detailState == ResourceDetailInstallState.WrongHandlerType)
            pending.Add("resource detail install (" + detailReason + ")");
        if (!IsSelectLeftImportPatched(module)) pending.Add("import modpack item");

        if (pending.Count == 0) return new(PatchState.AlreadyPatched, "all 5 UI sites already present");
        return new(PatchState.Ready, $"{pending.Count}/5 site(s) need patching: {string.Join(", ", pending)}");
    }

    // 2.99.0.0 still ships the pre-restriction shape for four of the five sites
    // (only the resource-detail install button was cut), so the probe has to be
    // per-site instead of keying off the update prompt alone.
    private static bool IsUpdatePromptPatched(ModuleDef module)
    {
        foreach (var type in module.GetTypes())
        foreach (var method in type.Methods.Where(m => m.HasBody))
        {
            var ins = method.Body.Instructions;
            for (var i = 0; i < ins.Count; i++)
            {
                if (ins[i].OpCode != OpCodes.Ldstr || ins[i].Operand is not string s || s != "Minecraft 更新提示")
                    continue;

                // anchor on the "确定" button, then read the label that follows it
                for (var j = i + 1; j < Math.Min(i + 12, ins.Count); j++)
                {
                    if (ins[j].OpCode != OpCodes.Ldstr || ins[j].Operand is not string ok || ok != "确定") continue;
                    var next = ins.Skip(j + 1).Take(3).FirstOrDefault(x => x.OpCode == OpCodes.Ldstr);
                    return next?.Operand is string label && label == "下载";
                }
                return false;
            }
        }
        return false;
    }

    private static bool IsModDisabledPatched(ModuleDef module)
    {
        var ins = FindMethod(FindType(module, "PCL.PageInstanceModDisabled"), "BtnDownload_Loaded").Body?.Instructions;
        return ins is { Count: > 0 } &&
               ins[0].OpCode == OpCodes.Ldstr &&
               ins[0].Operand is string s && s == "UiHiddenPageDownload";
    }

    private static bool IsLaunchEmptyStatePatched(ModuleDef module)
    {
        var ins = FindMethod(FindType(module, "PCL.PageLaunchLeft"), "RefreshButtonsUI").Body?.Instructions;
        return ins?.Any(i => i.Operand is string s && s == "UiHiddenPageDownload") == true;
    }

    private static bool IsResourceDetailPatched(ModuleDef module)
        => InspectResourceDetailInstall(module, out _) == ResourceDetailInstallState.Patched;

    private static bool IsSelectLeftImportPatched(ModuleDef module)
    {
        var ins = FindMethod(FindType(module, "PCL.PageSelectLeft"), "McFolderListUI").Body?.Instructions;
        if (ins is null) return false;

        var titleIndex = -1;
        for (var i = 0; i < ins.Count; i++)
        {
            if (ins[i].OpCode == OpCodes.Ldstr && ins[i].Operand is string s && s == "导入整合包")
            {
                titleIndex = i;
                break;
            }
        }
        if (titleIndex < 0) return false;

        for (var i = titleIndex; i < Math.Min(titleIndex + 30, ins.Count); i++)
        {
            if (ins[i].OpCode.Code is not (Code.Stloc_1 or Code.Stloc_S)) continue;
            var window = ins.Skip(i + 1).Take(12).ToList();
            return window.Any(x => x.OpCode == OpCodes.Ldsfld && x.Operand is IField f && f.Name == "FrmSelectLeft") &&
                   window.Any(x => x.Operand is IMethod m && m.Name == "get_PanList") &&
                   window.Any(x => x.Operand is IMethod m && m.Name == "Add");
        }
        return false;
    }

    private static ProbeResult ProbeModpackInstall(ModuleDef module)
    {
        var modpack = FindType(module, "PCL.ModModpack");
        var entry = modpack.Methods.FirstOrDefault(m => m.Name == "ModpackInstall" && m.MethodSig.Params.Count == 0);
        var install = modpack.Methods.FirstOrDefault(m => m.Name == "ModpackInstall" && m.MethodSig.Params.Count == 3);
        if (entry?.Body is null || install?.Body is null) return new(PatchState.Missing, "ModpackInstall overload missing");

        // 2.99.2.0 keeps the real file picker and the ten-target switch in the
        // binary, but guards both entry points with a runtime HasDeveloperKey
        // property. The old probes only looked for the removed throw text, so
        // they mistook the guarded original for an already rebuilt switch.
        var entryGuard = HasDeveloperKeyGuard(entry);
        var installGuard = HasDeveloperKeyGuard(install);
        if (entryGuard || installGuard)
            return new(PatchState.Ready,
                $"HasDeveloperKey guard present (entry={entryGuard}, install={installGuard})");

        var hasRestriction = install.Body.Instructions.Any(i => i.Operand is string s && s.Contains("为遵守相关法律法规", StringComparison.Ordinal));
        var hasSwitch = install.Body.Instructions.Any(i => i.OpCode == OpCodes.Switch);
        if (hasSwitch && !hasRestriction) return new(PatchState.AlreadyPatched, "dispatch switch already present");

        var installMethods = modpack.Methods.Count(m => m.Name.String.StartsWith("InstallPack", StringComparison.Ordinal));
        if (hasRestriction && installMethods >= 7)
            return new(PatchState.Ready, "restriction throw + 7 install methods");

        return new(PatchState.Missing, "ModpackInstall shape mismatch");
    }

    private static bool HasDeveloperKeyGuard(MethodDef method) =>
        method.HasBody && method.Body.Instructions.Any(i =>
            (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt) &&
            i.Operand is IMethod m &&
            m.Name == "get_HasDeveloperKey" &&
            m.DeclaringType?.FullName == "PCL.ModSecret");

    private static ProbeResult ProbeForceFullPackage(ModuleDef module)
    {
        var latest = FindLatestFullPackageRoute(module);
        if (latest is not null)
        {
            return latest.Kind == FullPackageRouteKind.LatestPatched
                ? new(PatchState.AlreadyPatched, "updater already skips delta patches and uses the full package")
                : new(PatchState.Ready, "DownloadLatestPCL delta-patch loop found; full-package fallback reachable");
        }

        try
        {
            var (method, branch) = FindUpdateRoute(module, allowPatched: true);
            if (branch.OpCode == OpCodes.Br || branch.OpCode == OpCodes.Br_S)
                return TargetsDownloadUrls(branch, method.Body)
                    ? new(PatchState.AlreadyPatched, "updater already routed to DownloadUrls")
                    : new(PatchState.Missing, "unconditional branch does not target DownloadUrls");
            return new(PatchState.Ready, "UpdateMark gateway found");
        }
        catch (InvalidOperationException ex)
        {
            return new(PatchState.Missing, ex.Message);
        }
    }

    private static ProbeResult ProbeDisableSelfUpdate(ModuleDef module)
    {
        var method = FindMethod(FindType(module, "PCL.ModSecret"), "UpdateStart");
        return method.Body.Instructions.Count == 1 && method.Body.Instructions[0].OpCode == OpCodes.Ret
            ? new(PatchState.AlreadyPatched, "UpdateStart already stubbed")
            : new(PatchState.Ready, "UpdateStart present");
    }

    private static int CountCallPattern(CilBody body, string getter, string setter, Code valueCode)
    {
        var ins = body.Instructions;
        var count = 0;
        for (var i = 1; i + 2 < ins.Count; i++)
        {
            if (ins[i - 1].OpCode != OpCodes.Ldarg_0) continue;
            if (ins[i].OpCode != OpCodes.Callvirt || ins[i].Operand is not IMethod get || get.Name != getter) continue;
            if (ins[i + 1].OpCode.Code != valueCode) continue;
            if (ins[i + 2].OpCode != OpCodes.Callvirt || ins[i + 2].Operand is not IMethod set || set.Name != setter) continue;
            count++;
        }
        return count;
    }

    private static int CountPageIdPattern(CilBody body)
    {
        var ins = body.Instructions;
        var count = 0;
        for (var i = 1; i + 1 < ins.Count; i++)
        {
            if (ins[i - 1].OpCode == OpCodes.Ldarg_0 &&
                ins[i].OpCode == OpCodes.Ldc_I4_2 &&
                ins[i + 1].OpCode == OpCodes.Stfld &&
                ins[i + 1].Operand is IField f && f.Name == "PageID")
                count++;
        }
        return count;
    }

}
