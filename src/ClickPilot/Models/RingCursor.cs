using System.IO;

namespace ClickPilot.Models;

internal static class RingCursor
{
    // RT_CURSOR 리소스는 클릭 지점, BITMAPINFOHEADER, 아래부터 쌓는 BGRA 픽셀과 AND 마스크 순이다.
    internal static byte[] Create(int size)
    {
        if (size is < 16 or > 256) throw new ArgumentOutOfRangeException(nameof(size));
        int center = size / 2;
        int stride = (size + 31) / 32 * 4;
        byte[] mask = new byte[size * stride];
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write((short)center);
        writer.Write((short)center);
        writer.Write(40);
        writer.Write(size);
        writer.Write(2 * size);
        writer.Write((short)1);
        writer.Write((short)32);
        writer.Write(new byte[24]);
        for (int row = 0; row < size; row++)
        for (int x = 0; x < size; x++)
        {
            int dx = x - center, dy = size - 1 - row - center;
            double radius = Math.Sqrt(dx * dx + dy * dy) * 32 / size;
            uint color = radius switch
            {
                <= 1.5 or >= 8 and <= 10.5 => 0xFFFF334E,
                <= 2.5 or >= 7 and <= 11.5 => 0xFFFFFFFF,
                <= 3 or >= 6 and <= 12.5 => 0xFF291622,
                _ => 0
            };
            writer.Write(color);
            if (color == 0) mask[row * stride + x / 8] |= (byte)(128 >> (x % 8));
        }
        writer.Write(mask);
        return stream.ToArray();
    }
}
