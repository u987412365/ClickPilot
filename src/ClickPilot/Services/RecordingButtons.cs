namespace ClickPilot.Services;

// 버튼을 놓는 위치가 달라져도 누른 순간의 전달 여부를 유지한다.
internal sealed class RecordingButtons
{
    private readonly bool[] blocked = new bool[3];

    public static int Button(int message) => message switch
    {
        0x201 or 0x202 => 0,
        0x204 or 0x205 => 1,
        0x207 or 0x208 => 2,
        _ => -1
    };

    public static bool IsDown(int message) => message is 0x201 or 0x204 or 0x207;

    public bool Suppress(int message, bool ownWindow, bool injected)
    {
        int button = Button(message);
        if (button < 0 || injected) return false;
        if (IsDown(message)) return blocked[button] = !ownWindow;
        bool suppress = blocked[button];
        blocked[button] = false;
        return suppress;
    }
}
