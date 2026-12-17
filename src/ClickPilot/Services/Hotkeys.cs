namespace ClickPilot.Services;

internal enum Hotkey { Toggle = 1, Pause, Window, Emergency, Record, Preview }

internal interface IHotkeyRegistry
{
    bool Register(Hotkey action, int functionKey, bool control);
    bool Unregister(Hotkey action);
}

internal sealed class Hotkeys(IHotkeyRegistry registry)
{
    private readonly HashSet<Hotkey> registered = [];
    public bool Has(Hotkey action) => registered.Contains(action);
    public bool CanStart { get; private set; }
    public string? Warning { get; private set; }

    public void Configure(int toggle, int pause, int window, int record, int preview)
    {
        if (!Clear())
        {
            Warning = "단축키 해제 실패 · 앱을 다시 시작하세요";
            return;
        }
        List<string> failed = [];
        void Bind(Hotkey action, int key, bool control = false)
        {
            if (registry.Register(action, key, control)) registered.Add(action);
            else failed.Add(control ? "Ctrl+F12" : $"F{key}");
        }
        Bind(Hotkey.Emergency, 12, true);
        if (new[] { toggle, pause, window, record, preview }.Distinct().Count() != 5)
        {
            Warning = "단축키가 중복됩니다";
            return;
        }
        Bind(Hotkey.Toggle, toggle);
        Bind(Hotkey.Pause, pause);
        Bind(Hotkey.Window, window);
        Bind(Hotkey.Record, record);
        Bind(Hotkey.Preview, preview);
        CanStart = Has(Hotkey.Toggle) && Has(Hotkey.Emergency);
        Warning = failed.Count == 0 ? null : $"단축키 등록 실패 · {string.Join(", ", failed)}";
    }

    public bool Clear()
    {
        CanStart = false;
        foreach (var action in registered.ToArray())
            if (registry.Unregister(action)) registered.Remove(action);
        return registered.Count == 0;
    }
}
