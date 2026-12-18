using ClickPilot.Services;
using System.Runtime.InteropServices;
using ClickPilot.Models;

namespace ClickPilot.Interop;

internal sealed class CoordinateRecorder(Action<ClickPoint> append) : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public Rect Monitor, Work; public uint Flags; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseEvent { public Point Location; public uint Data, Flags, Time; public nuint Extra; }
    private delegate nint Hook(int code, nint message, nint data);

    [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(Point point, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(nint handle, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint process);
    [DllImport("kernel32.dll")] private static extern nint GetModuleHandle(string? name);
    [DllImport("user32.dll")] private static extern nint SetWindowsHookEx(int id, Hook hook, nint module, uint thread);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint handle);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint handle, int code, nint message, nint data);

    private Hook? callback;
    private bool active;
    private nint handle;

    public static (int X, int Y) Cursor()
    {
        if (!GetCursorPos(out var point)) throw new InvalidOperationException("커서 위치 확인 실패");
        return (point.X, point.Y);
    }

    public static WorkArea? ScreenAt(int x, int y)
    {
        var handle = MonitorFromPoint(new Point { X = x, Y = y }, 0);
        if (handle == 0) return null;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(handle, ref info)) throw new InvalidOperationException("모니터 정보를 읽을 수 없습니다.");
        var rect = info.Monitor;
        return new(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    public static void CoverScreen(nint hwnd, WorkArea screen)
    {
        // 첫 이동으로 DPI가 바뀔 수 있으므로 물리 픽셀 크기를 다시 적용한다.
        for (int i = 0; i < 2; i++)
            if (!SetWindowPos(hwnd, -1, screen.Left, screen.Top, screen.Right - screen.Left,
                screen.Bottom - screen.Top, 0x10)) throw new InvalidOperationException("미리보기 창을 배치할 수 없습니다.");
    }

    public static WorkArea CursorMonitor()
    {
        var (x, y) = Cursor();
        return MonitorArea(x, y);
    }

    private static WorkArea MonitorArea(int x, int y)
    {
        var monitor = MonitorFromPoint(new Point { X = x, Y = y }, 2);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfo(monitor, ref info)) throw new InvalidOperationException("작업 영역 확인 실패");
        return new(info.Work.Left, info.Work.Top, info.Work.Right, info.Work.Bottom);
    }

    public static void Center(nint hwnd, WorkArea area)
    {
        // 모니터 이동으로 DPI가 바뀌면 변경된 창 크기를 다시 측정한다.
        for (int i = 0; i < 2; i++)
        {
            if (!GetWindowRect(hwnd, out var rect)) throw new InvalidOperationException("기록 창 크기 확인 실패");
            var (x, y) = area.Center(rect.Right - rect.Left, rect.Bottom - rect.Top);
            if (!SetWindowPos(hwnd, 0, x, y, 0, 0, 0x15)) throw new InvalidOperationException("기록 창 배치 실패");
        }
    }

    public void Start()
    {
        callback = OnMouse;
        handle = SetWindowsHookEx(14, callback, GetModuleHandle(null), 0);
        if (handle == 0) throw new InvalidOperationException("마우스 기록을 시작하지 못했습니다.");
        active = true;
    }

    private readonly RecordingButtons buttons = new();

    private nint OnMouse(int code, nint message, nint data)
    {
        int msg = (int)message;
        int button = RecordingButtons.Button(msg);
        if (active && code == 0 && button >= 0)
        {
            var input = Marshal.PtrToStructure<MouseEvent>(data);
            var point = input.Location;
            bool down = RecordingButtons.IsDown(msg);
            bool own = down && GetWindowThreadProcessId(WindowFromPoint(point), out var pid) != 0 &&
                pid == Environment.ProcessId;
            if (buttons.Suppress(msg, own, (input.Flags & 1) != 0))
            {
                if (down) append(new ClickPoint(point.X, point.Y, button));
                return 1;
            }
        }
        return CallNextHookEx(0, code, message, data);
    }

    public void Dispose()
    {
        active = false;
        if (handle != 0 && !UnhookWindowsHookEx(handle))
        {
            // 해제 실패 시 Windows가 호출할 수 있는 델리게이트를 프로세스 종료까지 유지한다.
            GCHandle.Alloc(callback);
            throw new InvalidOperationException("마우스 기록 해제 실패 · 앱을 종료하세요.");
        }
        handle = 0;
        callback = null;
    }
}
