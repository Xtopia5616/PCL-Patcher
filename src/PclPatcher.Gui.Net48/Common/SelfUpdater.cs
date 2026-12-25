#nullable enable

using System.Net;

namespace PclPatcher.Gui.Net48;

/// <summary>A downloaded and verified GUI waiting for its helper process to install it.</summary>
internal sealed class PreparedUpdate
{
    public string Tag { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string StagedPath { get; set; } = string.Empty;
    public string Sha256 { get; set; } = string.Empty;
    public long Size { get; set; }
}

/// <summary>
/// Downloads a newer single-file GUI from this project's own GitHub release,
/// verifies it against the release's SHA-256 file, and hands installation to a
/// helper process. A running exe cannot overwrite itself on Windows, so the
/// verified new exe is started once with <c>--apply-update</c>: it waits for the
/// old GUI to exit, atomically replaces the installed exe (keeping a backup),
/// launches the new version, and rolls back if any step fails.
///
/// The download host is a compile-time constant. Feed metadata only supplies
/// the release tag, which is validated and used on that fixed HTTPS endpoint;
/// it can never redirect the download to another host. The checksum is
/// mandatory and both the downloaded bytes and the final replacement are
/// checked against it.
/// </summary>
internal static class SelfUpdater
{
    public const string AssetName = "PclPatcher.Gui.Net48.exe";
    public const string ChecksumAssetName = AssetName + ".sha256";
    public const string ApplySwitch = "--apply-update";

    private const string OfficialReleaseBase =
        "https://github.com/Xtopia5616/PCL-Patcher/releases/download/";

    private const long MaxPackageBytes = 128L * 1024 * 1024;
    private const int MaxChecksumChars = 16 * 1024;
    private const int DownloadTimeoutMs = 15000;
    private const int ReadWriteTimeoutMs = 30000;
    private const int ParentExitTimeoutMs = 30000;

    private static readonly Regex TagPattern =
        new Regex("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$", RegexOptions.CultureInvariant);

    private static readonly Regex Sha256Pattern =
        new Regex("^[0-9a-fA-F]{64}$", RegexOptions.CultureInvariant);

    private static readonly Regex ChecksumLinePattern = new Regex(
        @"(?im)^\s*([0-9a-f]{64})(?:\s+\*?" + Regex.Escape(AssetName) + @")?\s*$",
        RegexOptions.CultureInvariant);

    public static string UpdateLogPath => IOPath.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PclPatcher", "update.log");

    /// <summary>
    /// Release-download base, always ending in '/'. The environment override is
    /// compiled in only for separate loopback end-to-end test builds; official
    /// builds ignore it and can only download from <see cref="OfficialReleaseBase"/>.
    /// </summary>
    private static string ReleaseBase
    {
        get
        {
#if PCLPATCHER_UPDATE_TEST_HOOKS
            var test = Environment.GetEnvironmentVariable("PCLPATCHER_UPDATE_TEST_BASE");
            if (!string.IsNullOrWhiteSpace(test))
                return test!.Trim().TrimEnd('/') + "/";
#endif
            return OfficialReleaseBase;
        }
    }

    public static void Log(string message)
    {
        try
        {
            var path = UpdateLogPath;
            var directory = IOPath.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
            File.AppendAllText(path,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + message +
                Environment.NewLine,
                new UTF8Encoding(false));
        }
        catch
        {
            // Diagnostics must never break checking or updating.
        }
    }

    /// <summary>
    /// Downloads and verifies the GUI asset for a NewerVersion result. Safe to
    /// call from a background thread; <paramref name="progress"/> may also run
    /// on that thread.
    /// </summary>
    public static PreparedUpdate PrepareUpdate(UpdateCheckResult check, Action<string>? progress = null)
    {
        if (check is null) throw new ArgumentNullException(nameof(check));
        if (check.State != UpdateCheckState.NewerVersion)
            throw new InvalidOperationException("当前结果不是可安装的新版本");

        var current = check.CurrentVersion ?? string.Empty;
        var latest = check.LatestVersion ?? string.Empty;
        var tag = check.TagName?.Trim() ?? string.Empty;
        if (!TagPattern.IsMatch(tag))
            throw new InvalidDataException("发布标签格式不受支持");
        if (!string.Equals(UpdateChecker.Normalize(tag), latest, StringComparison.Ordinal))
            throw new InvalidDataException("发布标签与版本号不一致");
        if (UpdateChecker.CompareVersions(current, latest) >= 0)
            throw new InvalidOperationException("当前版本不早于待安装版本");

        var tagPath = Uri.EscapeDataString(tag);
        var releaseBase = ReleaseBase + tagPath + "/";
        progress?.Invoke("正在获取 v" + latest + " 的 SHA-256 校验值…");
        Log("update prepare start: " + current + " -> " + latest + " (" + tag + ")");

        string? updateRoot = null;
        string? part = null;
        try
        {
            var checksumText = DownloadString(releaseBase + Uri.EscapeDataString(ChecksumAssetName));
            var expectedHash = ParseChecksum(checksumText);

            updateRoot = IOPath.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PclPatcher", "updates", tag);
            Directory.CreateDirectory(updateRoot);
            var staged = IOPath.Combine(updateRoot, AssetName);
            part = staged + ".part-" + Guid.NewGuid().ToString("N");

            progress?.Invoke("正在下载 v" + latest + " …");
            var size = DownloadFile(releaseBase + Uri.EscapeDataString(AssetName), part, percent =>
            {
                if (percent >= 0 && (percent == 0 || percent == 100 || percent % 10 == 0))
                    progress?.Invoke("正在下载 v" + latest + " … " + percent + "%");
            });

            progress?.Invoke("正在校验下载文件的 SHA-256 …");
            var actualHash = Sha256File(part);
            if (!string.Equals(actualHash, expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(
                    "更新包 SHA-256 与发布校验值不一致（期望 " + Short(expectedHash) +
                    "，实际 " + Short(actualHash) + "）");

            var fileVersion = UpdateChecker.Normalize(FileVersionInfo.GetVersionInfo(part).FileVersion);
            if (fileVersion is null || UpdateChecker.CompareVersions(fileVersion, latest) != 0)
                throw new InvalidDataException("更新包文件版本与发布版本不一致");

            if (File.Exists(staged)) File.Delete(staged);
            File.Move(part, staged);
            Log("update prepared: " + latest + " size=" + size + " sha256=" + actualHash);
            return new PreparedUpdate
            {
                Tag = tag,
                Version = latest,
                StagedPath = staged,
                Sha256 = actualHash,
                Size = size
            };
        }
        catch (Exception ex)
        {
            try { if (part is not null && File.Exists(part)) File.Delete(part); } catch { }
            try { if (Directory.Exists(updateRoot) && !Directory.EnumerateFileSystemEntries(updateRoot).Any()) Directory.Delete(updateRoot); } catch { }
            Log("update prepare failed: " + ex.Message);
            throw;
        }
    }

    internal static string ParseChecksum(string text)
    {
        var matches = ChecksumLinePattern.Matches(text ?? string.Empty);
        if (matches.Count != 1) throw new InvalidDataException("发布校验文件格式不正确");
        return matches[0].Groups[1].Value.ToLowerInvariant();
    }

    /// <summary>
    /// Starts the verified staged GUI in helper mode. The helper waits for this
    /// process to exit and then replaces the installed exe.
    /// </summary>
    public static bool LaunchApplyHelper(PreparedUpdate update, out string? error)
    {
        error = null;
        try
        {
            if (update is null || !File.Exists(update.StagedPath))
                throw new FileNotFoundException("已校验的更新包不存在");
            if (!string.Equals(Sha256File(update.StagedPath), update.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("暂存的更新包在安装前发生变化");

            var target = CurrentExecutablePath();
            if (!string.Equals(IOPath.GetFileName(target), AssetName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("自动更新仅支持从发布的单文件 GUI 运行");

            var parent = Process.GetCurrentProcess().Id;
            var originalArgs = BuildOriginalArguments();
            var helperArgs = ApplySwitch + " " + parent + " " +
                             EncodeToken(target) + " " + update.Sha256 + " " +
                             EncodeToken(originalArgs);
            var start = new ProcessStartInfo
            {
                FileName = update.StagedPath,
                Arguments = helperArgs,
                WorkingDirectory = IOPath.GetDirectoryName(update.StagedPath) ?? string.Empty,
                UseShellExecute = false
            };
            var helper = Process.Start(start);
            if (helper is null) throw new InvalidOperationException("无法启动更新辅助进程");
            Log("update helper started: pid=" + helper.Id + " parent=" + parent + " target=" + target);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            Log("update helper launch failed: " + ex.Message);
            return false;
        }
    }

    public static bool IsApplyMode(string[] args)
        => args != null && args.Length > 0 && args[0] == ApplySwitch;

    /// <summary>
    /// Entry point of the staged new exe in helper mode. Returns a process exit
    /// code; never opens the GUI or loads PCL.
    /// </summary>
    public static int ApplyFromArgs(string[] args)
    {
        string? temp = null;
        string? backup = null;
        string? target = null;
        string? originalArgs = null;
        var launched = false;
        var mayHaveBackup = false;
        try
        {
            if (args is null || args.Length < 5) throw new ArgumentException("缺少更新辅助参数");
            if (!int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parentPid) || parentPid <= 0)
                throw new ArgumentException("无效的父进程 ID");
            target = DecodeToken(args[2]);
            var expectedHash = args[3];
            originalArgs = DecodeToken(args[4]);
            if (string.IsNullOrEmpty(target) || !IOPath.IsPathRooted(target) ||
                !string.Equals(IOPath.GetFileName(target), AssetName, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("更新目标路径不受支持");
            if (!Sha256Pattern.IsMatch(expectedHash)) throw new ArgumentException("无效的 SHA-256");
            expectedHash = expectedHash.ToLowerInvariant();

            var self = CurrentExecutablePath();
            if (!string.Equals(Sha256File(self), expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("更新辅助程序自身的 SHA-256 校验失败");
            if (!File.Exists(target)) throw new FileNotFoundException("找不到原 PCL Patcher 主程序", target);

            Log("update apply start: target=" + target + " expected=" + expectedHash);
            WaitForParent(parentPid);

            var directory = IOPath.GetDirectoryName(target) ?? throw new InvalidOperationException("无效的目标目录");
            temp = target + ".update-" + Guid.NewGuid().ToString("N") + ".tmp";
            backup = target + ".update-old";
            File.Copy(self, temp, true);
            if (!string.Equals(Sha256File(temp), expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("复制到安装目录后的更新包校验失败");
            if (File.Exists(backup)) File.Delete(backup);

            mayHaveBackup = true;
            ReplaceWithBackup(temp, target, backup);
            temp = null;
            if (!string.Equals(Sha256File(target), expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("替换后的主程序 SHA-256 校验失败");

            var start = new ProcessStartInfo
            {
                FileName = target,
                Arguments = originalArgs,
                WorkingDirectory = directory,
                UseShellExecute = false
            };
            var child = Process.Start(start) ?? throw new InvalidOperationException("无法启动更新后的 PCL Patcher");
            if (child.WaitForExit(350) && child.HasExited)
                throw new InvalidOperationException("更新后的 PCL Patcher 启动后立即退出（退出码 " + child.ExitCode + "）");
            launched = true;

            try { if (File.Exists(backup)) File.Delete(backup); } catch { }
            Log("update apply success: pid=" + child.Id + " target=" + target + " sha256=" + expectedHash);
            return 0;
        }
        catch (Exception ex)
        {
            Log("update apply failed: " + ex);
            if (!launched && !string.IsNullOrEmpty(target) && !string.IsNullOrEmpty(backup))
            {
                try
                {
                    // Never restore a stale backup from an earlier interrupted
                    // attempt: only this run may have created it.
                    if (mayHaveBackup && File.Exists(backup))
                    {
                        if (File.Exists(target)) File.Delete(target);
                        File.Move(backup, target);
                        Log("update apply rolled back to previous exe");
                    }
                    // The old GUI has exited by now in every normal failure
                    // path, so bring it back instead of leaving the user with
                    // an error and no window.
                    if (File.Exists(target)) Process.Start(new ProcessStartInfo(target, originalArgs ?? string.Empty)
                    {
                        WorkingDirectory = IOPath.GetDirectoryName(target) ?? string.Empty,
                        UseShellExecute = false
                    });
                }
                catch (Exception rollbackError)
                {
                    Log("update rollback/relaunch failed: " + rollbackError.Message);
                }
            }
            try
            {
                MessageBox.Show(
                    "自动更新未能完成：" + ex.Message + "\n\n请重新打开 PCL Patcher；如仍失败，请从 GitHub 发布页手动下载最新版本。",
                    "PCL Patcher 自动更新", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch { }
            return 1;
        }
        finally
        {
            if (!string.IsNullOrEmpty(temp))
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
        }
    }

    /// <summary>Best-effort cleanup of staging files and backups from earlier updates.</summary>
    public static void ScheduleCleanup()
    {
        var target = CurrentExecutablePath();
        Task.Run(() =>
        {
            // The helper may still be exiting when the new GUI starts. Retry
            // briefly; every deletion is optional.
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var remaining = false;
                try
                {
                    foreach (var file in SiblingCleanupFiles(target))
                    {
                        try
                        {
                            if (File.Exists(file)) File.Delete(file);
                            if (File.Exists(file)) remaining = true;
                        }
                        catch { remaining = true; }
                    }

                    var root = IOPath.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "PclPatcher", "updates");
                    if (Directory.Exists(root))
                    {
                        foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                        {
                            try
                            {
                                File.Delete(file);
                                if (File.Exists(file)) remaining = true;
                            }
                            catch { remaining = true; }
                        }
                        foreach (var directory in Directory.GetDirectories(root, "*", SearchOption.AllDirectories)
                                     .OrderByDescending(d => d.Length))
                        {
                            try { Directory.Delete(directory, false); } catch { remaining = true; }
                        }
                        try { Directory.Delete(root, false); } catch { remaining = true; }
                    }
                }
                catch
                {
                    remaining = false; // cleanup must never affect the app
                }
                if (!remaining) return;
                Thread.Sleep(400);
            }
        });
    }

    private static IEnumerable<string> SiblingCleanupFiles(string target)
    {
        var directory = IOPath.GetDirectoryName(target);
        if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) yield break;
        var old = target + ".update-old";
        if (File.Exists(old)) yield return old;
        foreach (var temp in Directory.GetFiles(directory, IOPath.GetFileName(target) + ".update-*.tmp"))
            yield return temp;
    }

    private static void WaitForParent(int parentPid)
    {
        try
        {
            using var parent = Process.GetProcessById(parentPid);
            if (!parent.WaitForExit(ParentExitTimeoutMs))
                throw new TimeoutException("等待旧版 PCL Patcher 退出超时，更新已取消");
        }
        catch (ArgumentException)
        {
            // Already exited between launching the helper and this check.
        }
    }

    private static void ReplaceWithBackup(string temp, string target, string backup)
    {
        try
        {
            File.Replace(temp, target, backup, true);
            return;
        }
        catch (PlatformNotSupportedException)
        {
            // Non-NTFS fallback: move old aside, then move new into place.
        }

        File.Move(target, backup);
        try
        {
            File.Move(temp, target);
        }
        catch
        {
            File.Move(backup, target);
            throw;
        }
    }

    private static string DownloadString(string url)
    {
        try
        {
            using var response = GetFinalResponse(CreateRequest(url));
            using var stream = response.GetResponseStream() ?? throw new WebException("更新服务器返回空响应");
            using var memory = new MemoryStream();
            var buffer = new byte[1024];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                memory.Write(buffer, 0, read);
                if (memory.Length > MaxChecksumChars) throw new InvalidDataException("发布校验文件过大");
            }
            return Encoding.UTF8.GetString(memory.ToArray());
        }
        catch (WebException ex) when (ex.Response is HttpWebResponse response)
        {
            throw new InvalidOperationException("获取更新校验值失败：GitHub 返回 HTTP " + (int)response.StatusCode, ex);
        }
    }

    private static long DownloadFile(string url, string destination, Action<int>? progress)
    {
        try
        {
            using var response = GetFinalResponse(CreateRequest(url));
            var total = response.ContentLength;
            if (total > MaxPackageBytes) throw new InvalidDataException("更新包超过允许的最大体积");
            using var input = response.GetResponseStream() ?? throw new WebException("更新服务器返回空响应");
            using var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            var buffer = new byte[81920];
            long written = 0;
            var lastPercent = -1;
            int read;
            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                output.Write(buffer, 0, read);
                written += read;
                if (written > MaxPackageBytes) throw new InvalidDataException("更新包超过允许的最大体积");
                if (total > 0)
                {
                    var percent = (int)(written * 100 / total);
                    if (percent != lastPercent)
                    {
                        lastPercent = percent;
                        progress?.Invoke(percent);
                    }
                }
            }
            output.Flush(true);
            if (written == 0) throw new InvalidDataException("下载的更新包为空");
            if (total > 0 && written != total) throw new IOException("更新包下载不完整");
            progress?.Invoke(100);
            return written;
        }
        catch (WebException ex) when (ex.Response is HttpWebResponse response)
        {
            throw new InvalidOperationException("下载更新包失败：GitHub 返回 HTTP " + (int)response.StatusCode, ex);
        }
    }

    private static HttpWebRequest CreateRequest(string url)
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        var uri = new Uri(url, UriKind.Absolute);
        if (uri.Scheme != Uri.UriSchemeHttps && !uri.IsLoopback)
            throw new InvalidOperationException("自动更新只允许通过 HTTPS 下载");
        var request = (HttpWebRequest)WebRequest.Create(uri);
        request.UserAgent = "PCL-Patcher/" + (UpdateChecker.CurrentVersion ?? "unknown") + " (+" + UpdateChecker.RepositoryUrl + ")";
        request.Timeout = DownloadTimeoutMs;
        request.ReadWriteTimeout = ReadWriteTimeoutMs;
        request.KeepAlive = false;
        // Redirects are followed explicitly so every hop must remain HTTPS
        // (GitHub release assets redirect to a signed objects.githubusercontent.com URL).
        request.AllowAutoRedirect = false;
        request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        if (uri.IsLoopback) request.Proxy = null;
        return request;
    }

    private static HttpWebResponse GetFinalResponse(HttpWebRequest request)
    {
        const int maxRedirects = 6;
        for (var redirects = 0; ; redirects++)
        {
            var response = (HttpWebResponse)request.GetResponse();
            var code = (int)response.StatusCode;
            if (code != 301 && code != 302 && code != 303 && code != 307 && code != 308)
                return response;

            var location = response.Headers[HttpResponseHeader.Location];
            var from = request.RequestUri;
            response.Close();
            if (redirects >= maxRedirects) throw new WebException("更新下载重定向次数过多");
            if (string.IsNullOrWhiteSpace(location)) throw new WebException("更新下载重定向缺少目标地址");

            Uri next;
            try { next = new Uri(from, location.Trim()); }
            catch (UriFormatException ex) { throw new WebException("更新下载重定向地址无效", ex); }
            var loopbackHop = from.IsLoopback && next.IsLoopback;
            if (next.Scheme != Uri.UriSchemeHttps && !loopbackHop)
                throw new InvalidDataException("自动更新的下载重定向不是 HTTPS，已拒绝继续");
            request = CreateRequest(next.AbsoluteUri);
        }
    }

    private static string CurrentExecutablePath()
    {
        var path = Process.GetCurrentProcess().MainModule?.FileName;
        if (string.IsNullOrEmpty(path)) path = Assembly.GetEntryAssembly()?.Location;
        if (string.IsNullOrEmpty(path)) throw new InvalidOperationException("无法确定当前主程序路径");
        return IOPath.GetFullPath(path!);
    }

    private static string Sha256File(string path) => PclPatchState.Sha256(path);

    private static string Short(string hash) => hash.Length <= 12 ? hash : hash.Substring(0, 12) + "…";

    private static string BuildOriginalArguments()
    {
        var args = Environment.GetCommandLineArgs().Skip(1).ToArray();
        return string.Join(" ", args.Select(QuoteArgument));
    }

    private static string QuoteArgument(string arg)
    {
        if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0) return arg;
        var sb = new StringBuilder("\"");
        var backslashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\') { backslashes++; continue; }
            if (c == '"')
            {
                sb.Append('\\', backslashes * 2 + 1);
                sb.Append('"');
                backslashes = 0;
                continue;
            }
            if (backslashes > 0)
            {
                sb.Append('\\', backslashes);
                backslashes = 0;
            }
            sb.Append(c);
        }
        if (backslashes > 0) sb.Append('\\', backslashes * 2);
        sb.Append('"');
        return sb.ToString();
    }

    private static string EncodeToken(string text)
    {
        if (text.Length == 0) return "-";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(text))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    }

    private static string DecodeToken(string token)
    {
        if (token == "-") return string.Empty;
        var text = token.Replace('-', '+').Replace('_', '/');
        switch (text.Length % 4)
        {
            case 2: text += "=="; break;
            case 3: text += "="; break;
            case 0: break;
            default: throw new FormatException("无效的更新辅助参数");
        }
        return Encoding.UTF8.GetString(Convert.FromBase64String(text));
    }
}
