namespace ClickPilot.Models;

internal readonly record struct PreviewMarker(int Number, int X, int Y, int LabelX, int LabelY);

internal static class PreviewLayout
{
    // 실제 좌표는 고정하고 번호만 가까운 빈 곳으로 옮긴다. 화면 밖 항목도 순번을 유지한다.
    public static IEnumerable<PreviewMarker> Arrange(ClickPoint[] points, WorkArea screen, int diameter)
    {
        int width = screen.Right - screen.Left, height = screen.Bottom - screen.Top;
        int radius = diameter / 2 + 2;
        int step = diameter + 6;
        var positions = new Dictionary<(int, int), (int X, int Y)>();
        var nextOffsets = new Dictionary<(int, int), int>();
        var offsets = Offsets(Math.Max(width, height) / step + 1).Take(4096).ToArray();
        for (int i = 0; i < points.Length; i++)
        {
            int x = points[i].X - screen.Left, y = points[i].Y - screen.Top;
            if (x < 0 || x >= width || y < 0 || y >= height) continue;
            int cx = Math.Clamp(x, radius, width - radius);
            int cy = Math.Clamp(y, radius, height - radius);
            // 같은 위치가 반복되면 이미 검사한 자리는 건너뛴다.
            int next = nextOffsets.GetValueOrDefault((cx, cy));
            while (next < offsets.Length)
            {
                var (dx, dy) = offsets[next++];
                int left = cx + dx * step, top = cy + dy * step;
                if (left < radius || left > width - radius || top < radius || top > height - radius) continue;
                // 격자 경계 양쪽의 가까운 번호도 중복으로 본다.
                int col = left / step, row = top / step;
                if (Overlaps(col, row, left, top)) continue;
                positions[(col, row)] = (left, top);
                yield return new(i + 1, x, y, left, top);
                break;
            }
            nextOffsets[(cx, cy)] = next;
        }

        bool Overlaps(int col, int row, int x, int y)
        {
            for (int a = col - 1; a <= col + 1; a++)
            for (int b = row - 1; b <= row + 1; b++)
                if (positions.TryGetValue((a, b), out var p) && Math.Abs(p.X - x) < step && Math.Abs(p.Y - y) < step)
                    return true;
            return false;
        }
    }

    private static IEnumerable<(int X, int Y)> Offsets(int limit)
    {
        yield return (0, 0);
        for (int r = 1; r <= limit; r++)
        {
            for (int j = 1 - r; j < r; j++)
            {
                yield return (r, j);
                yield return (-r, j);
            }
            for (int j = -r; j <= r; j++)
            {
                yield return (j, r);
                yield return (j, -r);
            }
        }
    }
}
