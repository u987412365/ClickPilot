using System.Text.Json.Serialization;

namespace ClickPilot.Models;

// null이면 메인 창의 버튼·방식·간격을 따른다.
public sealed record ClickPoint([property: JsonRequired] int X, [property: JsonRequired] int Y, int? Button = null, int? Method = null, int? DelayMs = null)
{
    public bool IsValid() => X is > -1000000 and < 1000000 && Y is > -1000000 and < 1000000 &&
        Button is null or (>= 0 and <= 2) && Method is null or (>= 0 and <= 2) &&
        DelayMs is null or (> 0 and < 360000000);

    [JsonIgnore] public string ButtonLabel => Button switch { 0 => "왼쪽", 1 => "오른쪽", 2 => "가운데", _ => "기본" };
    [JsonIgnore] public string MethodLabel => Method switch { 0 => "단일", 1 => "더블", 2 => "트리플", _ => "기본" };
    [JsonIgnore] public string DelayLabel => DelayMs?.ToString() ?? "기본 간격";
}

internal readonly record struct WorkArea(int Left, int Top, int Right, int Bottom)
{
    public (int X, int Y) Center(int width, int height) =>
        (Left + (Right - Left - width) / 2, Top + (Bottom - Top - height) / 2);
}
