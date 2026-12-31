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

    public string WindowStatusText => DisplayMode == WindowDisplayMode.HideWindow ? "已隐藏" : "显示";

    public string TaskbarStatusText => DisplayMode switch
    {
        WindowDisplayMode.TaskbarOnly => "仅隐藏任务栏",
        WindowDisplayMode.HideWindow => "已隐藏（随窗口）",
        _ => "正常显示"
    };
}
