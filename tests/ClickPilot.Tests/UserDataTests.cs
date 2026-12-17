using ClickPilot.Models;
using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Tests;

public sealed class UserDataTests : IDisposable
{
    private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("ClickPilotTests-");
    private string PathOf(string name) => Path.Combine(directory.FullName, name);
    private UserDataStore Open() => new(directory.FullName);

    [Fact]
    public void RoundTripKeepsBothRepeatValuesAndStartsIdle()
    {
        var store = Open();
        var (settings, preset) = store.Load();
        var changed = preset with { RepeatMode = 2, Count = 123, DurationSeconds = 234, IntervalMilliseconds = 500 };
        Assert.True(store.Save(settings with { Pinned = true, ShowOnStop = false }, changed));

        var (options, restored) = Open().Load();
        var model = new MainViewModel();
        model.Restore(options, restored);
        Assert.True(model.Pinned);
        Assert.False(model.ShowOnStop);
        Assert.Equal("대기 중", model.Status);
        Assert.Equal(changed, model.Capture(new()));
    }

    [Fact]
    public void BadInputDoesNotReplaceValidNumbers()
    {
        var model = new MainViewModel();
        var previous = new ClickPreset { IntervalMilliseconds = 50, Count = 111 };
        model.Count.Text = "-1";
        model.Seconds.Text = model.Milliseconds.Text = "0";
        model.PositionIndex = 2;
        Assert.Equal(previous with { PositionMode = 2 }, model.Capture(previous));
    }

    [Fact]
    public void MissingPropertiesUseDefaults()
    {
        File.WriteAllText(PathOf("settings.json"), """{"pinned":true}""");
        var (settings, _) = Open().Load();
        Assert.Equal(new AppSettings { Pinned = true }, settings);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{"presets":[{"intervalMilliseconds":0}]}""")]
    public void RecoveryPreservesLastGoodBackup(string damaged)
    {
        var store = Open();
        var (settings, preset) = store.Load();
        Assert.True(store.Save(settings, preset));
        Assert.True(store.Save(settings, preset with { Count = 70 }));
        File.WriteAllText(PathOf("presets.json"), damaged);
        var recovery = Open();
        var (_, restored) = recovery.Load();
        Assert.True(recovery.Recovered);
        Assert.Equal(preset, restored);
        Assert.True(recovery.Save(settings, restored));
        Assert.Equal(File.ReadAllText(PathOf("presets.json")), File.ReadAllText(PathOf("presets.backup.json")));
    }

    [Theory]
    [InlineData("broken", "broken")]
    [InlineData("""{"version":2}""", "{}")]
    public void UnreadableSettingsStayIntactAndPresetStillSaves(string original, string backup)
    {
        File.WriteAllText(PathOf("settings.json"), original);
        File.WriteAllText(PathOf("settings.backup.json"), backup);
        var store = Open();
        var (settings, preset) = store.Load();
        Assert.True(store.Blocked);
        Assert.False(store.Save(settings, preset with { Count = 90 }));
        Assert.Equal(original, File.ReadAllText(PathOf("settings.json")));
        Assert.Equal(backup, File.ReadAllText(PathOf("settings.backup.json")));
        Assert.Equal(90, Open().Load().Preset.Count);
    }

    [Fact]
    public void WriteFailureCanBeRetried()
    {
        var store = Open();
        var (settings, preset) = store.Load();
        Assert.True(store.Save(settings, preset));
        var changed = settings with { Pinned = true };
        var path = PathOf("settings.json");
        if (OperatingSystem.IsWindows())
        {
            using (File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.False(store.Save(changed, preset));
        }
        else
        {
            // Unix에서는 열린 파일도 교체할 수 있으므로 대상 경로를 디렉터리로 막는다.
            File.Move(path, path + ".original");
            Directory.CreateDirectory(path);
            Assert.False(store.Save(changed, preset));
            Directory.Delete(path);
            File.Move(path + ".original", path);
        }
        Assert.True(store.Save(changed, preset));
        Assert.True(Open().Load().Settings.Pinned);
        Assert.Empty(directory.GetFiles("*.tmp"));
    }

    [Fact]
    public void ClickOptionsRoundTripKeepsLastValidKeysAndCountdown()
    {
        var store = Open();
        var (settings, preset) = store.Load();
        var model = new MainViewModel { LockCursor = true, ToggleKey = 7, PauseKey = 8, WindowKey = 9, PreviewKey = 11 };
        model.Countdown.Text = "12";
        var valid = model.CaptureSettings(settings);
        model.ToggleKey = 8;
        model.Countdown.Text = "61";
        Assert.True(store.Save(model.CaptureSettings(valid), model.Capture(preset)));
        var (options, restored) = Open().Load();
        var next = new MainViewModel();
        next.Restore(options, restored);
        Assert.Equal((7, 8, 9), (next.ToggleKey, next.PauseKey, next.WindowKey));
        Assert.Equal(11, next.PreviewKey);
        Assert.Equal(12, next.Countdown.Value);
        Assert.True(next.LockCursor);
        Assert.True(next.Idle);
    }

    [Fact]
    public void LegacySettingsKeepExistingF7Assignment()
    {
        File.WriteAllText(PathOf("settings.json"), """{"toggleKey":7,"windowKey":8}""");
        var (settings, preset) = Open().Load();
        var model = new MainViewModel();
        model.Restore(settings, preset);
        Assert.Equal((7, 8, 9), (model.ToggleKey, model.WindowKey, model.PreviewKey));
        Assert.False(model.HasInvalidInput);
        Assert.False((settings with { PreviewKey = 12 }).IsValid());
        Assert.Equal(9, model.CaptureSettings(settings).PreviewKey);
    }

    [Fact]
    public void CoordinatesAndRecordKeySurviveRestart()
    {
        var store = Open();
        var (settings, preset) = store.Load();
        ClickPoint[] points = [new(-70, 80, 1, 100), new(1, 2)];
        Assert.True(store.Save(settings with { RecordKey = 10 }, preset with { PositionMode = 2, Points = points }));
        var (options, restored) = Open().Load();
        var next = new MainViewModel();
        next.Restore(options, restored);
        Assert.Equal(points, next.Points);
        Assert.Equal(10, next.RecordKey);
        Assert.False(next.Recording);
        Assert.True(next.Idle);
    }

    public void Dispose() => directory.Delete(recursive: true);
}
