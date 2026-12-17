namespace ClickPilot.Models;

public sealed record WindowBounds(double Left, double Top, double Width, double Height);

public sealed record AppSettings
{
    public int Version { get; init; } = 1;
    public bool Pinned { get; init; }
    public bool HideOnStart { get; init; } = true;
    public bool ShowOnStop { get; init; } = true;
    public WindowBounds? MainWindow { get; init; }
    public string LastPresetId { get; init; } = "default";

    public bool IsValid() => Version == 1 && LastPresetId == "default" &&
        (MainWindow is null || (Math.Abs(MainWindow.Left) < 1_000_000 && Math.Abs(MainWindow.Top) < 1_000_000 &&
        MainWindow.Width > 0 && MainWindow.Height > 0));
}

public sealed record ClickPreset
{
    public string Id { get; init; } = "default";
    public string Name { get; init; } = "기본 프리셋";
    public int MouseButton { get; init; }
    public int Method { get; init; }
    public int IntervalMilliseconds { get; init; } = 1500;
    public int RepeatMode { get; init; } = 1;
    public int Count { get; init; } = 30;
    public int DurationSeconds { get; init; } = 60;
    public int PositionMode { get; init; }

    public bool IsValid() => Id == "default" && Name == "기본 프리셋" &&
        MouseButton is >= 0 and <= 2 && Method is >= 0 and <= 2 && PositionMode is >= 0 and <= 2 &&
        RepeatMode is >= 0 and <= 2 && IntervalMilliseconds is > 0 and < 360_000_000 &&
        Count is >= 1 and <= 999999 && DurationSeconds is >= 1 and <= 999999;
}

public sealed record PresetFile
{
    public int Version { get; init; } = 1;
    public ClickPreset[] Presets { get; init; } = [new()];
    public bool IsValid() => Version == 1 && Presets is [ClickPreset preset] && preset.IsValid();
}
