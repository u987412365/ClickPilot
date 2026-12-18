using ClickPilot.Services;
using ClickPilot.ViewModels;

namespace ClickPilot.Tests;

public sealed class ExecutionTests
{
    private sealed class Registry(Hotkey? unavailable = null) : IHotkeyRegistry
    {
        public readonly Dictionary<Hotkey, (int Key, bool Control)> Keys = [];
        public bool Register(Hotkey action, int functionKey, bool control) =>
            action != unavailable && Keys.TryAdd(action, (functionKey, control));
        public bool Unregister(Hotkey action) => Keys.Remove(action);
    }

    private sealed class Mouse : IMouseInput
    {
        public int Groups;
        public bool Released;
        public void Move(int x, int y) => throw new InvalidOperationException();
        public void Click(int button) => Groups++;
        public void LockCursor() { }
        public void Release() => Released = true;
    }

    [Fact]
    public async Task PreviewKeyCanBeChangedAndOnlyRunsWhenIdle()
    {
        var registry = new Registry();
        var model = new MainViewModel();
        var mouse = new Mouse();
        model.Attach(new Hotkeys(registry), mouse);
        int previews = 0;
        model.PreviewRequested += () => previews++;
        Assert.Equal((7, false), registry.Keys[Hotkey.Preview]);
        model.Handle(Hotkey.Preview, false);
        model.PreviewKey = 4;
        Assert.Contains("중복", model.KeyWarning);
        Assert.False(model.CanToggle);
        model.PreviewKey = 10;
        Assert.Equal((10, false), registry.Keys[Hotkey.Preview]);
        model.Handle(Hotkey.Preview, true);
        model.SetRecording(true);
        model.Handle(Hotkey.Preview, true);
        model.SetRecording(false);
        model.Handle(Hotkey.Toggle, true);
        model.Handle(Hotkey.Preview, false);
        model.Handle(Hotkey.Pause, false);
        model.Handle(Hotkey.Preview, false);
        await model.StopAsync();
        Assert.Equal(2, previews);
        Assert.Equal(0, mouse.Groups);
    }

    [Fact]
    public void UnavailablePreviewKeyDoesNotBlockStart()
    {
        var model = new MainViewModel();
        model.Attach(new Hotkeys(new Registry(Hotkey.Preview)), new Mouse());
        Assert.Contains("F7", model.KeyWarning);
        Assert.True(model.CanToggle);
        model.PreviewRequested += () => Assert.Fail("등록되지 않은 미리보기 키");
        model.Handle(Hotkey.Preview, true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingStopKeyBlocksBothStartPaths(bool emergency)
    {
        var registry = new Registry(emergency ? Hotkey.Emergency : Hotkey.Toggle);
        var model = new MainViewModel();
        model.Attach(new Hotkeys(registry), new Mouse());
        Assert.False(model.CanToggle);
        Assert.Contains("등록 실패", model.Status);
        model.ToggleClick.Execute(null);
        model.Handle(Hotkey.Toggle, true);
        Assert.True(model.Idle);
    }

    [Fact]
    public void DuplicateAndReassignedKeysAreCheckedAndReleased()
    {
        var registry = new Registry();
        var keys = new Hotkeys(registry);
        var model = new MainViewModel();
        model.Attach(keys, new Mouse());
        Assert.Equal((12, true), registry.Keys[Hotkey.Emergency]);
        model.ToggleKey = 5;
        Assert.False(model.CanToggle);
        model.ToggleKey = 9;
        Assert.Equal((9, false), registry.Keys[Hotkey.Toggle]);
        Assert.True(model.CanToggle);
        Assert.True(keys.Clear());
        Assert.Empty(registry.Keys);
    }

    [Fact]
    public void InvalidVisibleFieldsAndEmptyCoordinatesPreventStart()
    {
        var model = new MainViewModel();
        model.Attach(new Hotkeys(new Registry()), new Mouse());
        model.Count.Text = "-1";
        model.Handle(Hotkey.Toggle, true);
        Assert.True(model.Idle);
        model.ModeIndex = 2;
        model.Duration.Text = "1000000";
        Assert.False(model.CanToggle);
        model.ModeIndex = 0;
        Assert.True(model.CanToggle);
        model.Milliseconds.Text = model.Seconds.Text = "0";
        Assert.False(model.CanToggle);
        model.Milliseconds.Text = "100";
        model.PositionIndex = 1;
        Assert.False(model.CanToggle);
        model.PositionIndex = 2;
        Assert.Contains("좌표", model.Status);
        model.ToggleClick.Execute(null);
        Assert.True(model.Idle);
    }

    [Fact]
    public async Task EmergencyDuringPausedCountdownRestoresHiddenWindow()
    {
        var model = new MainViewModel { ShowOnStop = false, ModeIndex = 0 };
        var mouse = new Mouse();
        model.Attach(new Hotkeys(new Registry()), mouse);
        bool visible = true;
        model.VisibilityRequested += show => visible = show;
        model.ToggleClick.Execute(null);
        Assert.False(visible);
        model.Handle(Hotkey.Pause, false);
        Assert.Equal("일시정지", model.Status);
        Assert.DoesNotContain("%", model.Progress);
        model.Handle(Hotkey.Emergency, false);
        await model.StopAsync().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(visible);
        Assert.True(model.Idle);
        Assert.Equal(0, mouse.Groups);
        Assert.True(mouse.Released);
    }

    [Fact]
    public async Task RecordingAndPlaybackAreMutuallyExclusive()
    {
        var model = new MainViewModel();
        var registry = new Registry();
        model.Attach(new Hotkeys(registry), new Mouse());
        model.RecordingRequested += model.SetRecording;
        Assert.Equal((4, false), registry.Keys[Hotkey.Record]);
        model.Handle(Hotkey.Record, true);
        model.Handle(Hotkey.Toggle, true);
        Assert.True(model.Recording && model.Idle);
        model.Handle(Hotkey.Emergency, true);
        Assert.False(model.Recording);
        model.Handle(Hotkey.Toggle, true);
        model.Handle(Hotkey.Record, true);
        Assert.False(model.Recording);
        Assert.False(model.Idle);
        await model.StopAsync();
    }

    [Fact]
    public async Task PinnedWindowOverridesAutomaticHiding()
    {
        var model = new MainViewModel { Pinned = true, HideOnStart = true, ShowOnStop = false };
        model.Attach(new Hotkeys(new Registry()), new Mouse());
        var requests = new List<bool>();
        model.VisibilityRequested += requests.Add;
        model.Handle(Hotkey.Toggle, false);
        model.Handle(Hotkey.Pause, true);
        await model.StopAsync();
        Assert.Equal(new[] { true }, requests);
    }

    [Fact]
    public async Task WindowConflictPreventsAutomaticHiding()
    {
        var model = new MainViewModel();
        model.Attach(new Hotkeys(new Registry(Hotkey.Window)), new Mouse());
        bool visible = true;
        model.VisibilityRequested += show => visible = show;
        model.Handle(Hotkey.Toggle, true);
        Assert.False(model.Idle);
        Assert.True(visible);
        model.Handle(Hotkey.Toggle, true);
        await model.StopAsync().WaitAsync(TimeSpan.FromSeconds(2));
        Assert.True(model.Idle);
    }
}
