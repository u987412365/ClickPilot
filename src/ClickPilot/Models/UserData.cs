namespace ClickPilot.Models;

public sealed record WindowBounds(double Left, double Top, double Width, double Height);

public sealed record AppSettings
{
    public int Version { get; init; } = 1;
    public int CountdownSeconds { get; init; } = 3;
    public int ToggleKey { get; init; } = 3;
    public int RecordKey { get; init; } = 4;
    public int PauseKey { get; init; } = 5;
    public int WindowKey { get; init; } = 6;
    // 이전 파일에는 미리보기 키가 없다. 기존 키를 유지하고 비어 있는 키를 배정한다.
    public int? PreviewKey { get; init; }
    internal int ResolvePreviewKey() => PreviewKey ?? new[] { 7, 8, 9, 10, 11, 6, 5, 4, 3, 2, 1 }
        .First(key => key != ToggleKey && key != PauseKey && key != WindowKey && key != RecordKey);
    private static bool ValidKey(int key) => key is >= 1 and <= 11;
    public bool CheckUpdates { get; init; } = true;
    public bool Pinned { get; init; }
    public bool HideOnStart { get; init; } = true;
    public bool ShowOnStop { get; init; } = true;
    public WindowBounds? MainWindow { get; init; }
    public string LastPresetId { get; init; } = "default";

    public bool IsValid() => Version == 1 && ClickPreset.ValidId(LastPresetId) &&
        CountdownSeconds is >= 0 and <= 60 && ValidKey(RecordKey) && ValidKey(ToggleKey) && ValidKey(PauseKey) && ValidKey(WindowKey) &&
        (PreviewKey is null || ValidKey(PreviewKey.Value)) &&
        (MainWindow is null || (Math.Abs(MainWindow.Left) < 1_000_000 && Math.Abs(MainWindow.Top) < 1_000_000 &&
        MainWindow.Width > 0 && MainWindow.Height > 0));
}

public sealed record ClickPreset
{
    public string Id { get; init; } = "default";
    public string Name { get; init; } = "기본 프리셋";
    public int MouseButton { get; init; }
    public int IntervalMilliseconds { get; init; } = 1500;
    public int RepeatMode { get; init; } = 1;
    public int Count { get; init; } = 30;
    public int DurationSeconds { get; init; } = 60;
    public ClickPoint[] Points { get; init => field = value is { Length: 0 } ? Array.Empty<ClickPoint>() : value; } = Array.Empty<ClickPoint>();
    public ClickPoint? Target(long group) => PositionMode switch
    {
        1 => Points[0],
        2 => Points[group % Points.Length],
        _ => null
    };

    public bool LockCursor { get; init; }
    public int PositionMode { get; init; }

    public static bool ValidId(string id) => id == "default" || Guid.TryParseExact(id, "N", out _);
    public static bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) &&
        name.Length <= 40 && name == name.Trim() && !name.Any(char.IsControl);

    public bool IsValid() => ValidId(Id) && ValidName(Name) &&
        Points != null && Points.All(point => point != null && point.IsValid()) &&
        MouseButton is >= 0 and <= 2 && PositionMode is >= 0 and <= 2 &&
        RepeatMode is >= 0 and <= 2 && IntervalMilliseconds is > 0 and < 360_000_000 &&
        Count is >= 1 and <= 999999 && DurationSeconds is >= 1 and <= 999999;
}

public sealed record PresetFile
{
    public int Version { get; init; } = 1;
    public const int CurrentVersion = 2;
    public ClickPreset[] Presets { get; init; } = [new()];
    internal PresetFile Replace(ClickPreset updated)
    {
        int index = Array.FindIndex(Presets, p => p.Id == updated.Id);
        if (index < 0) throw new InvalidOperationException("프리셋을 찾을 수 없습니다.");
        if (Presets[index] == updated) return this;
        ClickPreset[] copy = [.. Presets];
        copy[index] = updated;
        return this with { Presets = copy };
    }

    public bool IsValid() => Version is 1 or CurrentVersion && Presets is { Length: > 0 } &&
        Presets.All(p => p is not null && p.IsValid()) &&
        Presets.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Presets.Length &&
        Presets.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Presets.Length;
}
