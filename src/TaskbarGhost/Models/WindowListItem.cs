namespace TaskbarGhost.Models;

public sealed record WindowListItem(
    WindowInfo Window,
    WindowDisplayMode DisplayMode)
{
    public nint Handle => Window.Handle;
    public string HandleHex => Window.HandleHex;
    public uint ProcessId => Window.ProcessId;
    public string ProcessName => Window.ProcessName;
    public string ExecutablePath => Window.ExecutablePath;
    public string Title => Window.Title;
    public string ClassName => Window.ClassName;

    public string TaskbarStatusText => DisplayMode switch
    {
        WindowDisplayMode.TaskbarOnly => "已隐藏任务栏",
        WindowDisplayMode.HideWindow => "窗口已隐藏",
        _ => "正常显示"
    };
}
