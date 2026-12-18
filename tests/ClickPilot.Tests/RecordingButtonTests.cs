using ClickPilot.Services;

namespace ClickPilot.Tests;

public class RecordingButtonTests
{
    [Theory]
    [InlineData(0x201, 0x202, 0)]
    [InlineData(0x204, 0x205, 1)]
    [InlineData(0x207, 0x208, 2)]
    public void ReleaseFollowsPressAcrossWindowBoundaries(int down, int up, int button)
    {
        var state = new RecordingButtons();
        Assert.Equal(button, RecordingButtons.Button(down));
        Assert.False(state.Suppress(up, false, false));
        Assert.False(state.Suppress(down, true, false));
        Assert.False(state.Suppress(up, false, false));
        Assert.True(state.Suppress(down, false, false));
        Assert.False(state.Suppress(up, false, true));
        Assert.True(state.Suppress(up, true, false));
        Assert.False(state.Suppress(up, true, false));
    }

    [Fact]
    public void MixedButtonsDoNotBlockDragMovementOrScrolling()
    {
        var state = new RecordingButtons();
        Assert.False(state.Suppress(0x201, true, false));
        Assert.True(state.Suppress(0x204, false, false));
        foreach (int message in new[] { 0x200, 0x20A, 0x20E })
            Assert.False(state.Suppress(message, false, false));
        Assert.False(state.Suppress(0x202, false, false));
        Assert.True(state.Suppress(0x205, false, false));
    }
}
