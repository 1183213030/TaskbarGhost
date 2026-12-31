namespace TaskbarGhost.Models;

public sealed record WindowInfo(
    nint Handle,
    uint ProcessId,
    string ProcessName,
    string ExecutablePath,
    string Title,
    string ClassName)
{
    public string HandleHex => $"0x{Handle:X}";
}
