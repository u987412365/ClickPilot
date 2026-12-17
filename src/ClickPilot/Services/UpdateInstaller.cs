using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;

namespace ClickPilot.Services;

internal static class UpdateInstaller
{
    private static string Executable => Environment.ProcessPath ?? throw new InvalidOperationException();
    private static string DirectoryPath => Path.GetDirectoryName(Executable)!;
    private static string Stage(Guid id) => Path.Combine(DirectoryPath, $"ClickPilot.update-{id:N}.exe");
    private static string Signal(Guid id) => $"Local\\ClickPilot-{id:N}";

    private static Process Start(string file, params string[] arguments)
    {
        var info = new ProcessStartInfo(file) { UseShellExecute = false, WorkingDirectory = DirectoryPath };
        foreach (var arg in arguments) info.ArgumentList.Add(arg);
        return Process.Start(info) ?? throw new IOException("프로그램을 시작하지 못했습니다.");
    }

    internal static bool Matches(string path, string expected)
    {
        using var file = File.OpenRead(path);
        return string.Equals(Convert.ToHexString(SHA256.HashData(file)), expected, StringComparison.OrdinalIgnoreCase);
    }

    public static async Task PrepareAsync(ReleaseInfo release, IProgress<int> progress, CancellationToken token)
    {
        if (release.Version <= ReleaseClient.Current || !Path.GetFileName(Executable).Equals("ClickPilot.exe", StringComparison.OrdinalIgnoreCase)
            || File.Exists(Path.ChangeExtension(Executable, ".dll")))
            throw new InvalidOperationException("공식 단일 파일을 ClickPilot.exe 이름으로 실행하세요.");
        if (new DriveInfo(Path.GetPathRoot(Executable)!).AvailableFreeSpace < release.Size * 2 + 10485760)
            throw new IOException("디스크 여유 공간이 부족합니다.");
        var id = Guid.NewGuid();
        string stage = Stage(id);
        try
        {
            await ReleaseClient.DownloadAsync(release, stage, progress, token);
            token.ThrowIfCancellationRequested();
            using var file = File.OpenRead(stage);
            if (FileVersionInfo.GetVersionInfo(stage).FileVersion != $"{release.Version}.0" ||
                !Matches(stage, release.Hash)) throw new InvalidDataException("업데이트 파일 버전 또는 해시가 올바르지 않습니다.");
            using var started = new EventWaitHandle(false, EventResetMode.AutoReset, Signal(id));
            using var helper = Start(stage, "--apply-update", id.ToString("N"), Environment.ProcessId.ToString(), release.Hash);
            if (!started.WaitOne(TimeSpan.FromSeconds(30)))
            {
                if (!helper.HasExited) { helper.Kill(); helper.WaitForExit(5000); }
                throw new IOException("업데이트 준비 시간이 초과되었습니다.");
            }
        }
        catch
        {
            TryDelete(stage);
            throw;
        }
    }

    // 교체할 경로는 인수로 받지 않는다. 현재 보조 프로세스와 같은 폴더의 원본만 허용한다.
    internal static bool ValidPair(string helper, string original, Guid id) =>
        string.Equals(Path.GetFileName(helper), $"ClickPilot.update-{id:N}.exe", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Path.GetFileName(original), "ClickPilot.exe", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Path.GetDirectoryName(helper), Path.GetDirectoryName(original), StringComparison.OrdinalIgnoreCase);

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static void Apply(string[] args)
    {
        if (args is not ["--apply-update", var key, var pid, var hash] || !Guid.TryParseExact(key, "N", out var id)
            || !int.TryParse(pid, out int parentId) || parentId <= 0) throw new InvalidOperationException();
        using var original = Process.GetProcessById(parentId);
        string target = original.MainModule!.FileName;
        if (!ValidPair(Executable, target, id) || !Matches(Executable, hash) ||
            FileVersionInfo.GetVersionInfo(target).ProductName != "ClickPilot" ||
            File.GetAttributes(target).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidOperationException();
        using var handshake = EventWaitHandle.OpenExisting(Signal(id));
        using var install = new Mutex(false, @"Local\ClickPilot-Install");
        try { if (!install.WaitOne(0)) throw new InvalidOperationException(); }
        catch (AbandonedMutexException) { }
        try { ReplaceAfterExit(original, target, hash, handshake, key); }
        finally { install.ReleaseMutex(); }
    }

    private static void ReplaceAfterExit(Process original, string target, string hash, EventWaitHandle handshake, string key)
    {
        using var old = File.Open(target, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        var previousHash = Convert.ToHexString(SHA256.HashData(old));
        handshake.Set();
        if (!original.WaitForExit(60000)) return;
        old.Dispose();
        if (!Matches(target, previousHash)) throw new InvalidOperationException();
        string copy = Executable + ".new";
        string backup = Executable + ".bak";
        try
        {
            File.Copy(Executable, copy);
            if (!Matches(copy, hash)) throw new InvalidDataException();
            Replace(target, copy, backup, () =>
            {
                using var child = Start(target, "--updated", key);
                for (int i = 0; i < 300 && !child.HasExited; i++)
                    if (handshake.WaitOne(100) && !child.HasExited) return true;
                if (!child.HasExited) { child.Kill(); child.WaitForExit(5000); }
                return false;
            });
        }
        catch
        {
            if (Matches(target, previousHash)) Start(target).Dispose();
            throw;
        }
        finally { TryDelete(copy); }
    }

    internal static void Replace(string target, string copy, string backup, Func<bool> ready)
    {
        if (File.Exists(backup)) throw new IOException("백업 파일이 이미 존재합니다.");
        File.Replace(copy, target, backup);
        try
        {
            if (!ready()) throw new IOException("새 버전 시작 실패");
        }
        catch
        {
            File.Replace(backup, target, null);
            throw;
        }
        TryDelete(backup);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static void Confirm(string key)
    {
        if (!Guid.TryParseExact(key, "N", out var id)) return;
        using var signal = EventWaitHandle.OpenExisting(Signal(id));
        signal.Set();
        _ = Task.Run(async () =>
        {
            string path = Stage(id);
            try
            {
                using var self = File.OpenRead(Executable);
                if (!Matches(path, Convert.ToHexString(SHA256.HashData(self)))) return;
                for (int i = 0; i < 30 && File.Exists(path); i++)
                {
                    await Task.Delay(500);
                    TryDelete(path);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        });
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
