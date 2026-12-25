namespace PclPatcher;

internal static partial class Program
{
    // The profile table below is the single source of truth for supported PCL
    // builds. The GUIs read it through `PclPatcher --profiles` and render the
    // oldest built-in version ("2.99.0.0"), so adding a version never requires
    // touching UI code. The "+" range wording stays in CLI output. This has to
    // come from the built-in table, not Profiles[0]: the external file may hold
    // an adopted build older than the oldest supported one, and that must not
    // silently rewrite the advertised range.
    private static string KnownVersion => BuiltInProfiles[0].Version;
    private static string SupportedRange => KnownVersion + "+";

    private enum PatchState
    {
        Ready,
        AlreadyPatched,
        Missing
    }

    private sealed record ProbeResult(PatchState State, string Reason);

    /// <summary>
    /// One shipped PCL build. <paramref name="Channel"/> distinguishes the
    /// official release line from the snapshot (快照版) line: both carry the same
    /// numeric version, so the channel has to be part of a build's identity.
    /// <paramref name="Verified"/> marks the builds this project actually patched
    /// and launched; adopted (--adopt) entries stay false until someone confirms
    /// them, so "已收录" is never mistaken for "已验证".
    /// </summary>
    private sealed record PclProfile(
        string Version,
        string Sha256,
        IReadOnlyDictionary<string, string> Fingerprints,
        string Channel = "release",
        string Built = "",
        bool Verified = true,
        bool Auto = false)
    {
        public string Label => Channel == "release" ? Version : $"{Version} {ChannelLabel(Channel)}";
    }

    private static string ChannelLabel(string channel) => channel switch
    {
        "release" => "正式版",
        "snapshot" => "快照版",
        "beta" => "测试版",
        _ => "未识别渠道"
    };

    // Ordered from oldest to newest; the first entry defines the displayed range.
    // 2.99.0.0, 2.99.0.1 and 2.99.2.0 exist twice on purpose: the release build
    // and the snapshot share all seven fingerprints but are different binaries.
    // The intermediate 2.99.1.0 / 2.99.1.1 releases (2026-12-05) matter too:
    // 2.99.1.0 was archived twice during its release evening (two official
    // archives, same seven fingerprints, different bytes) and 2.99.1.1 moved
    // three anchors again. All three release hashes were verified 2026-12-25.
    // 2.99.2.0 (2026-12-20) then moved three anchors back to the 2.99.1.0
    // shapes and changed the patch code.
    private static readonly PclProfile[] BuiltInProfiles =
    {
        new(
            "2.99.0.0",
            "6b6e1260cb5a1d6a303855f1c60cab3d0bc1aebba7e40a964180188b271e7386",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "7b1ab7c438aa084f",
                ["PCL.ModModpack::ModpackInstall/3"] = "4943749626a46f7f",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "4d8b2fe8b97c1662",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Built: "2026-10-20"),
        new(
            "2.99.0.0",
            "5b64d6d540c376390470cea3ab99d47661e8bca81be2ba647ea83e7d2e9428fa",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "7b1ab7c438aa084f",
                ["PCL.ModModpack::ModpackInstall/3"] = "4943749626a46f7f",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "4d8b2fe8b97c1662",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Channel: "snapshot",
            Built: "2026-10-29"),
        new(
            "2.99.0.1",
            "0db34e19d9eeb6d496d20fabe786ec16bbd36ba6b0ccdc8d29cb7e909c114397",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "2c6c63d4e200f5ad",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "7b1ab7c438aa084f",
                ["PCL.ModModpack::ModpackInstall/3"] = "ac01defe0958b4e5",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "65a2299afca76eda",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "4d8b2fe8b97c1662",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "2b04d8e7d19c7058",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "0252d318cd8fb776"
            },
            Built: "2026-10-25"),
        new(
            "2.99.0.1",
            "2749aa5de361ff35a857dd0ca6ba4b0c8aecaa68fedeac413f54ce3899dba453",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "2c6c63d4e200f5ad",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "7b1ab7c438aa084f",
                ["PCL.ModModpack::ModpackInstall/3"] = "ac01defe0958b4e5",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "65a2299afca76eda",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "4d8b2fe8b97c1662",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "2b04d8e7d19c7058",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "0252d318cd8fb776"
            },
            Channel: "snapshot",
            Built: "2026-10-30"),
        new(
            "2.99.1.0",
            "c10adb284fdcb2ae160ddad00af799132763ac7d7f2990138399526d09bd8ccc",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "b72e7fb81e2e1f34",
                ["PCL.ModModpack::ModpackInstall/3"] = "86934e28811007d8",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "5ad3f128f863c19b",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Built: "2026-12-05"),
        new(
            "2.99.1.0",
            "8b88692d38a6908d23ff255e3dd8cd18b43bd9a2a7ae4e58323a3ca756650b29",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "b72e7fb81e2e1f34",
                ["PCL.ModModpack::ModpackInstall/3"] = "86934e28811007d8",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "5ad3f128f863c19b",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Built: "2026-12-05"),
        new(
            "2.99.1.1",
            "dc4590213f4f63d9a02b7de64b1919b66c04bf4a402398fb5e005f3897c1cc5c",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "b72e7fb81e2e1f34",
                ["PCL.ModModpack::ModpackInstall/3"] = "8ae1e4525cced9ed",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "f49d328555b68b0d",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "5ad3f128f863c19b",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "dc7f93d4f6399415"
            },
            Built: "2026-12-05"),
        new(
            "2.99.2.0",
            "8799c6f7dcfd09f02f3f9c74bcda03740210248798702094bca4c08bbfd8f985",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "b72e7fb81e2e1f34",
                ["PCL.ModModpack::ModpackInstall/3"] = "86934e28811007d8",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "5ad3f128f863c19b",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Built: "2026-12-20"),
        new(
            "2.99.2.0",
            "e06bbaf5a26d06105bfdafacac8cb9308bdf5725db5010e332d984cf5411add6",
            new Dictionary<string, string>
            {
                ["PCL.PageDownloadLeft::.ctor/0"] = "ca191eb64d73ba28",
                ["PCL.PageDownloadInstall::LoaderInit/0"] = "b72e7fb81e2e1f34",
                ["PCL.ModModpack::ModpackInstall/3"] = "86934e28811007d8",
                ["PCL.PageSelectLeft::McFolderListUI/0"] = "50ae28338eedcf07",
                ["PCL.PageDownloadResourceDetail::InitializeStackResourceVersions/1"] = "5ad3f128f863c19b",
                ["PCL.PageInstanceModDisabled::BtnDownload_Loaded/0"] = "b8d0ed182ea307bb",
                ["PCL.PageLaunchLeft::RefreshButtonsUI/0"] = "278163d78b8377b5"
            },
            Channel: "snapshot",
            Built: "2026-12-20")
    };

    /// <summary>
    /// Built-in profiles plus the ones adopted at runtime. The external file is
    /// what makes a new snapshot usable without rebuilding the tool: run
    /// <c>--adopt --save</c> on it once, and every later run (CLI and GUI) sees it.
    /// </summary>
    private static readonly PclProfile[] Profiles = LoadProfiles();

    private static string ExternalProfilePath
    {
        get
        {
            // PCLPATCHER_PROFILES lets a portable copy (or a test) keep its adopted
            // builds next to itself instead of in %LOCALAPPDATA%.
            var custom = Environment.GetEnvironmentVariable("PCLPATCHER_PROFILES");
            if (!string.IsNullOrWhiteSpace(custom)) return Path.GetFullPath(custom);
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PclPatcher", "profiles.tsv");
        }
    }

    private static PclProfile[] LoadProfiles()
    {
        var profiles = new List<PclProfile>(BuiltInProfiles);
        foreach (var profile in ReadExternalProfiles())
        {
            if (profiles.Any(p => string.Equals(p.Sha256, profile.Sha256, StringComparison.OrdinalIgnoreCase)))
                continue;
            profiles.Add(profile);
        }

        profiles.Sort((a, b) =>
        {
            var byVersion = Version.TryParse(a.Version, out var left) && Version.TryParse(b.Version, out var right)
                ? left.CompareTo(right)
                : string.CompareOrdinal(a.Version, b.Version);
            return byVersion != 0 ? byVersion : string.CompareOrdinal(a.Channel, b.Channel);
        });
        return profiles.ToArray();
    }

    // One tab separated line per adopted build:
    //   build <tab> version <tab> sha256 <tab> channel <tab> built <tab> key=fp;key=fp;… [<tab> auto]
    // "auto" marks a build the patcher recorded itself after a forced in-place
    // patch; it is always unverified and only saves the next run from --force.
    private static IEnumerable<PclProfile> ReadExternalProfiles()
    {
        string[] lines;
        try
        {
            if (!File.Exists(ExternalProfilePath)) yield break;
            lines = File.ReadAllLines(ExternalProfilePath);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;

            var fields = line.Split('\t');
            if (fields.Length < 6 || fields[0] != "build") continue;

            var version = fields[1].Trim();
            var sha = fields[2].Trim().ToLowerInvariant();
            if (version.Length == 0 || sha.Length != 64 || !sha.All(Uri.IsHexDigit)) continue;

            var fingerprints = new Dictionary<string, string>();
            foreach (var pair in fields[5].Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                var eq = pair.IndexOf('=');
                if (eq <= 0) continue;
                var key = pair.Substring(0, eq).Trim();
                var value = pair.Substring(eq + 1).Trim();
                if (key.Length > 0 && value.Length == 16) fingerprints[key] = value;
            }
            if (fingerprints.Count == 0) continue;

            yield return new PclProfile(version, sha, fingerprints,
                fields[3].Trim().Length == 0 ? "release" : fields[3].Trim(),
                fields[4].Trim(),
                Verified: false,
                Auto: fields.Length > 6 && fields[6].Trim() == "auto");
        }
    }

    private sealed record PatchStep(
        string Name,
        bool Required,
        Func<ModuleDef, ProbeResult> Probe,
        Func<ModuleDef, int> Apply,
        Action<ModuleDef> Verify);

    private static void CheckFingerprints(ModuleDef module, PclProfile profile, bool allowDrift)
    {
        var comparison = CompareFingerprints(module, profile);
        if (comparison.Differences.Count == 0)
        {
            Console.WriteLine($"fp     : all {profile.Fingerprints.Count} known method fingerprints match");
            return;
        }

        foreach (var (key, _) in comparison.Differences)
            Console.WriteLine($"fp     : {key,-55} DRIFT");
        foreach (var (_, detail) in comparison.Differences)
            Console.WriteLine("         " + detail);

        if (allowDrift)
        {
            Console.WriteLine("WARN   : method fingerprint drift; continuing because --force/--dry-run");
            return;
        }

        throw new InvalidOperationException("method fingerprint drift; pass --force to try anyway");
    }
}
