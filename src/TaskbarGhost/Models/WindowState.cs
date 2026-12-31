namespace TaskbarGhost.Models;

public sealed record WindowState(
    nint Handle,
    uint ProcessId,
    string ProcessName,
    string ExecutablePath,
    string Title,
    string ClassName,
    WindowDisplayMode Mode,
    bool IsTaskbarButtonHidden,
    bool IsWindowHidden,
    DateTimeOffset LastUpdatedUtc)
{
    public string HandleHex => $"0x{Handle:X}";
}
