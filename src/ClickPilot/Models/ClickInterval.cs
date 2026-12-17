namespace ClickPilot.Models;

public readonly record struct ClickInterval(int Hours, int Minutes, int Seconds, int Milliseconds)
{
    public int TotalMilliseconds => ((Hours * 60 + Minutes) * 60 + Seconds) * 1000 + Milliseconds;
    public double ClicksPerSecond(int clicksPerGroup) => 1000d * clicksPerGroup / TotalMilliseconds;
}
