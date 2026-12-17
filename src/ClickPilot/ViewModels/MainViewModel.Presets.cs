using ClickPilot.Models;

namespace ClickPilot.ViewModels;

public sealed partial class MainViewModel
{
    private PresetFile catalog = new();
    public bool CheckUpdates { get; set => Change(ref field, value); } = true;
    internal bool Restoring { get; private set; }
    public int PresetIndex { get; private set; }
    public string[] PresetNames => catalog.Presets.Select(p => p.Name).ToArray();
    internal ClickPreset Active => catalog.Presets[PresetIndex];

    internal void Initialize(AppSettings settings, PresetFile file)
    {
        catalog = file;
        PresetIndex = Math.Max(0, Array.FindIndex(file.Presets, p => p.Id == settings.LastPresetId));
        Restore(settings, Active);
        Notify(nameof(PresetNames), nameof(PresetIndex));
    }

    internal PresetFile CaptureCatalog() => catalog = catalog.Replace(Capture(Active));

    internal void ChangePreset(string action, string? name = null, int index = -1)
    {
        if (!Idle || Recording) throw new InvalidOperationException("먼저 실행과 기록을 종료하세요.");
        var list = CaptureCatalog().Presets.ToList();
        int selected = PresetIndex;
        if (action is "new" or "copy" or "rename")
        {
            name = name?.Trim() ?? "";
            if (!ClickPreset.ValidName(name)) throw new InvalidOperationException("이름은 1~40자로 입력하세요.");
            if (list.Any(p => (action != "rename" || p.Id != Active.Id) &&
                string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("이미 사용 중인 이름입니다.");
        }

        switch (action)
        {
            case "select":
                if (index < 0 || index >= list.Count) throw new InvalidOperationException("프리셋을 선택하세요.");
                selected = index;
                break;
            case "new":
            case "copy":
                var source = action == "copy" ? Active : new ClickPreset();
                list.Insert(++selected, source with { Id = Guid.NewGuid().ToString("N"), Name = name!, Points = [.. source.Points] });
                break;
            case "rename": list[selected] = Active with { Name = name! }; break;
            case "delete":
                if (list.Count == 1) throw new InvalidOperationException("프리셋은 하나 이상 필요합니다.");
                list.RemoveAt(selected);
                selected = Math.Min(selected, list.Count - 1);
                break;
            case "up":
            case "down":
                int other = selected + (action == "up" ? -1 : 1);
                if (other < 0 || other >= list.Count) return;
                (list[selected], list[other]) = (list[other], list[selected]);
                selected = other;
                break;
            case "sort":
                string id = Active.Id;
                list.Sort((a, b) => StringComparer.CurrentCultureIgnoreCase.Compare(a.Name, b.Name));
                selected = list.FindIndex(p => p.Id == id);
                break;
            default: throw new InvalidOperationException("지원하지 않는 프리셋 작업입니다.");
        }

        Restoring = true;
        try
        {
            catalog = catalog with { Presets = [.. list] };
            PresetIndex = selected;
            RestorePreset(Active);
            Notify(nameof(PresetNames), nameof(PresetIndex));
        }
        finally { Restoring = false; }
        Edited?.Invoke();
    }
}
