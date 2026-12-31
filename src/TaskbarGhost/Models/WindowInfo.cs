namespace TaskbarGhost.Models;

public sealed record WindowInfo(
    nint Handle,
    uint ProcessId,
    string ProcessName,
    string ExecutablePath,
    string Title,
    string ClassName,
    BrowserWindowDetails? BrowserDetails = null)
{
    public string HandleHex => $"0x{Handle:X}";

    public string AppUserModelId => BrowserDetails?.AppUserModelId ?? string.Empty;

    public string ProfileName => BrowserDetails?.ProfileName ?? string.Empty;

    public string ActiveUrl => BrowserDetails?.ActiveUrl ?? string.Empty;

    public IReadOnlyList<string> BrowserTabs => BrowserDetails?.Tabs ?? Array.Empty<string>();

    public bool HasBrowserDetails => BrowserDetails?.HasDetails ?? false;

    public string BrowserSummaryText => BrowserDetails?.FormatSummary() ?? string.Empty;
}
