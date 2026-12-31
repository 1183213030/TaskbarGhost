namespace TaskbarGhost.Models;

public sealed class AppSettings
{
    public const int DefaultScanIntervalMs = 1000;
    public const int MinScanIntervalMs = 500;
    public const int MaxScanIntervalMs = 10000;

    public bool AutoRulesEnabled { get; set; } = true;
    public int ScanIntervalMs { get; set; } = DefaultScanIntervalMs;
    public List<WindowRule> Rules { get; set; } = new();

    public void Normalize()
    {
        ScanIntervalMs = Math.Clamp(ScanIntervalMs, MinScanIntervalMs, MaxScanIntervalMs);
        Rules ??= new List<WindowRule>();
    }
}
