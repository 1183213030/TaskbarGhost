namespace TaskbarGhost.Models;

public sealed class AppSettings
{
    public const int DefaultScanIntervalMs = 1000;
    public const int MinScanIntervalMs = 500;
    public const int MaxScanIntervalMs = 10000;

    public const string DefaultHotKeyHideActive = "Ctrl+Alt+H";
    public const string DefaultHotKeyOpenRestoreList = "Ctrl+Alt+R";
    public const string DefaultHotKeyRestoreAll = "Ctrl+Alt+Shift+R";
    public const string DefaultHotKeyToggleMainWindow = "Ctrl+Alt+T";

    public bool AutoRulesEnabled { get; set; } = true;
    public int ScanIntervalMs { get; set; } = DefaultScanIntervalMs;
    public bool CloseToTray { get; set; } = true;
    public bool MinimizeToTray { get; set; } = true;
    public bool HideSelfFromTaskbar { get; set; } = false;
    public string HotKeyHideActive { get; set; } = DefaultHotKeyHideActive;
    public string HotKeyOpenRestoreList { get; set; } = DefaultHotKeyOpenRestoreList;
    public string HotKeyRestoreAll { get; set; } = DefaultHotKeyRestoreAll;
    public string HotKeyToggleMainWindow { get; set; } = DefaultHotKeyToggleMainWindow;
    public List<WindowRule> Rules { get; set; } = new();

    public void Normalize()
    {
        ScanIntervalMs = Math.Clamp(ScanIntervalMs, MinScanIntervalMs, MaxScanIntervalMs);
        HotKeyHideActive ??= DefaultHotKeyHideActive;
        HotKeyOpenRestoreList ??= DefaultHotKeyOpenRestoreList;
        HotKeyRestoreAll ??= DefaultHotKeyRestoreAll;
        HotKeyToggleMainWindow ??= DefaultHotKeyToggleMainWindow;
        Rules ??= new List<WindowRule>();
    }
}
