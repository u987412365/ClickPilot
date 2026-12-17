using System.Runtime.InteropServices;
using ClickPilot.Services;

namespace ClickPilot.Interop;

internal sealed class HotkeyRegistry(nint handle) : IHotkeyRegistry
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(nint window, int id);

    public bool Register(Hotkey action, int functionKey, bool control) =>
        RegisterHotKey(handle, (int)action, 0x4000u | (control ? 2u : 0u), (uint)(0x70 + functionKey - 1));

    public bool Unregister(Hotkey action) => UnregisterHotKey(handle, (int)action);
}
