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
        var changed = preset with { RepeatMode = 2, Count = 123, DurationSeconds = 234, Method = 2, IntervalMilliseconds = 500 };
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
        using (File.Open(PathOf("settings.json"), FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.False(store.Save(changed, preset));
        Assert.True(store.Save(changed, preset));
        Assert.True(Open().Load().Settings.Pinned);
        Assert.Empty(directory.GetFiles("*.tmp"));
    }

    public void Dispose() => directory.Delete(recursive: true);
}
