using System.Windows;
using System.Diagnostics;
using System.Runtime.InteropServices;
using ClickPilot.Models;

namespace ClickPilot.Interop;

// 같은 EXE의 별도 인스턴스가 커서를 관리한다. 메인 프로세스가 강제 종료돼도 복원한다.
internal sealed class RecordingCursor : IDisposable
{
    private readonly EventWaitHandle stop;
    private readonly Process worker;
    private static string Signal(Guid id) => $@"Local\ClickPilot-Cursor-{id:N}";

    private RecordingCursor(EventWaitHandle stop, Process worker)
    {
        this.stop = stop;
        this.worker = worker;
    }

    // 시스템 화살표가 빨간 원으로 교체되기 전에 기록 창 전용 사본을 만든다.
    private static readonly Lazy<System.Windows.Input.Cursor> arrow = new(() =>
    {
        var shared = LoadCursorW(0, 32512); // IDC_ARROW
        var copy = shared == 0 ? 0 : CopyIcon(shared);
        if (copy == 0) throw new InvalidOperationException("기록 창의 화살표 커서를 복사하지 못했습니다.");
        return System.Windows.Interop.CursorInteropHelper.Create(new ArrowHandle(copy));
    });

    internal static System.Windows.Input.Cursor WindowArrow => arrow.Value;

    private sealed class ArrowHandle : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
    {
        internal ArrowHandle(nint handle) : base(true) => SetHandle(handle);
        protected override bool ReleaseHandle() => DestroyIcon(handle);
    }

    [DllImport("user32.dll")] private static extern nint LoadCursorW(nint instance, nint name);
    [DllImport("user32.dll")] private static extern nint CopyIcon(nint icon);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(nint icon);

    internal static RecordingCursor Start()
    {
        var id = Guid.NewGuid();
        var stop = new EventWaitHandle(false, EventResetMode.ManualReset, Signal(id));
        try
        {
            var info = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
            info.ArgumentList.Add("--record-cursor");
            info.ArgumentList.Add(Environment.ProcessId.ToString());
            info.ArgumentList.Add(id.ToString("N"));
            return new(stop, Process.Start(info) ?? throw new InvalidOperationException());
        }
        catch (Exception ex)
        {
            stop.Dispose();
            throw new InvalidOperationException("기록 커서를 시작하지 못했습니다.", ex);
        }
    }

    internal void Check()
    {
        if (!worker.HasExited) return;
        if (worker.ExitCode != 1) Restore();
        throw new InvalidOperationException("기록 커서를 사용할 수 없습니다. 다른 기록 창을 닫고 다시 시도하세요.");
    }

    public void Dispose()
    {
        stop.Set();
        stop.Dispose();
        worker.Dispose();
    }

    [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] private static extern nint CreateIconFromResourceEx(
        byte[] data, int length, bool icon, uint version, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool SetSystemCursor(nint cursor, uint id);
    [DllImport("user32.dll")] private static extern bool SystemParametersInfoW(uint action, uint param, nint data, uint flags);

    private static bool Restore() => SystemParametersInfoW(0x0057, 0, 0, 0); // SPI_SETCURSORS

    internal static int Run(string[] args)
    {
        if (args is not ["--record-cursor", var pid, var key] || !int.TryParse(pid, out var parentId) ||
            !Guid.TryParseExact(key, "N", out var id)) return 1;
        try
        {
            using var parent = Process.GetProcessById(parentId);
            if (!string.Equals(parent.MainModule?.FileName, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase))
                return 1;
            using var stop = EventWaitHandle.OpenExisting(Signal(id));
            using var mutex = new Mutex(false, @"Local\ClickPilot-RecordingCursor");
            try { if (!mutex.WaitOne(1000)) return 1; }
            catch (AbandonedMutexException) { Restore(); }
            try
            {
                if (stop.WaitOne(0) || parent.HasExited) return 0;
                return ShowUntilStopped(stop, parent);
            }
            finally { mutex.ReleaseMutex(); }
        }
        catch (Exception) { return 1; }
    }

    private static int ShowUntilStopped(EventWaitHandle stop, Process parent)
    {
        int size = Math.Clamp(GetSystemMetrics(13), 32, 256);
        byte[] data = RingCursor.Create(size);
        bool restored = false;
        try
        {
            // 화살표, 텍스트, 십자선, 손 모양, 백그라운드 작업. SetSystemCursor가 핸들을 소비한다.
            foreach (uint role in new uint[] { 32512, 32513, 32515, 32649, 32650 })
            {
                nint cursor = CreateIconFromResourceEx(data, data.Length, false, 0x30000, size, size, 0);
                if (cursor == 0 || !SetSystemCursor(cursor, role)) return 1;
            }
            while (!stop.WaitOne(500) && !parent.HasExited) { }
        }
        finally
        {
            restored = Restore() || Restore();
            if (!restored) MessageBox.Show("마우스 속성에서 포인터 구성표를 다시 적용하세요.", "커서 복원 실패");
        }
        return restored ? 0 : 2;
    }
}
