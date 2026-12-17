using System.Runtime.InteropServices;
using ClickPilot.Services;

namespace ClickPilot.Interop;

internal sealed class MouseInput : IMouseInput
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseData
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public MouseData Mouse;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] Input[] inputs, int size);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ClipCursor(ref Rect rect);
    [DllImport("user32.dll", EntryPoint = "ClipCursor", SetLastError = true)]
    private static extern bool UnclipCursor(nint rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Point point, uint flags);

    public void Move(int x, int y)
    {
        if (MonitorFromPoint(new Point { X = x, Y = y }, 0) == 0)
            throw new InvalidOperationException("화면 밖 좌표입니다.");
        if (!SetCursorPos(x, y) || !GetCursorPos(out var actual) || actual.X != x || actual.Y != y)
            throw new InvalidOperationException("대상 좌표로 이동하지 못했습니다.");
    }

    private readonly Input[] batch = new Input[6];
    private bool locked;
    private uint pendingUp;

    public void LockCursor()
    {
        if (!GetCursorPos(out var point)) throw Error("커서 위치 확인 실패");
        var rect = new Rect { Left = point.X, Top = point.Y, Right = point.X + 1, Bottom = point.Y + 1 };
        if (!ClipCursor(ref rect)) throw Error("커서 고정 실패");
        locked = true;
    }

    public void Click(int button, int clicks)
    {
        uint down = button switch { 0 => 0x02, 1 => 0x08, 2 => 0x20, _ => throw new ArgumentOutOfRangeException(nameof(button)) };
        for (int i = 0; i < clicks * 2; i += 2)
        {
            batch[i].Mouse.Flags = down;
            batch[i + 1].Mouse.Flags = down << 1;
        }
        // 누름과 해제를 한 번에 보낸다. 홀수 개만 들어간 경우에만 해제가 필요하다.
        uint sent = SendInput((uint)clicks * 2, batch, Marshal.SizeOf<Input>());
        if (sent % 2 != 0) pendingUp = down << 1;
        if (sent != clicks * 2) throw Error("마우스 입력 실패");
    }

    public void Release()
    {
        try
        {
            if (pendingUp == 0) return;
            batch[0].Mouse.Flags = pendingUp;
            if (SendInput(1, batch, Marshal.SizeOf<Input>()) != 1) throw Error("버튼 해제 실패");
            pendingUp = 0;
        }
        finally
        {
            if (locked && !UnclipCursor(0)) throw Error("커서 고정 해제 실패");
            locked = false;
        }
    }

    private static InvalidOperationException Error(string message) =>
        new($"{message} (오류 {Marshal.GetLastPInvokeError()})");
}
