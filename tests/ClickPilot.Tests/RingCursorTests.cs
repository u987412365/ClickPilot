using ClickPilot.Models;

namespace ClickPilot.Tests;

public sealed class RingCursorTests
{
    [Theory]
    [InlineData(32)]
    [InlineData(40)]
    [InlineData(48)]
    [InlineData(64)]
    public void RingUsesCenteredHotspotAndTransparentInterior(int size)
    {
        var data = RingCursor.Create(size);
        int center = size / 2;
        int stride = (size + 31) / 32 * 4;
        Assert.Equal(44 + size * (size * 4 + stride), data.Length);
        Assert.Equal(center, BitConverter.ToUInt16(data, 0));
        Assert.Equal(center, BitConverter.ToUInt16(data, 2));
        Assert.Equal(size, BitConverter.ToInt32(data, 8));
        Assert.Equal(size * 2, BitConverter.ToInt32(data, 12));
        uint Pixel(int x, int y) => BitConverter.ToUInt32(data, 44 + 4 * ((size - 1 - y) * size + x));
        Assert.Equal(0xFFFF334Eu, Pixel(center, center));
        Assert.Equal(0u, Pixel(center, center + size / 8));
        Assert.Equal(0u, Pixel(0, 0));
        int radius = (int)Math.Round(size * 9.0 / 32);
        Assert.Equal(0xFFFF334Eu, Pixel(center - radius, center));
        Assert.Equal(Pixel(center - radius, center), Pixel(center, center + radius));
    }
}
