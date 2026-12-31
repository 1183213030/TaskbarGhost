using System.Runtime.InteropServices;

namespace TaskbarGhost.Services;

public interface IShortcutFileWriter
{
    void CreateShortcut(string shortcutPath, string targetPath, string workingDirectory, string description, string iconLocation);
    void DeleteShortcut(string shortcutPath);
    bool Exists(string shortcutPath);
}

internal sealed class WindowsShellShortcutWriter : IShortcutFileWriter
{
    public void CreateShortcut(
        string shortcutPath,
        string targetPath,
        string workingDirectory,
        string description,
        string iconLocation)
    {
        var directory = Path.GetDirectoryName(shortcutPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("Windows Script Host (WScript.Shell) 不可用，无法创建快捷方式。");

        object? shellObj = null;
        object? shortcutObj = null;
        try
        {
            shellObj = Activator.CreateInstance(shellType)
                ?? throw new InvalidOperationException("无法初始化 WScript.Shell COM 对象。");
            dynamic shell = shellObj;
            shortcutObj = shell.CreateShortcut(shortcutPath);
            dynamic shortcut = shortcutObj;
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDirectory;
            shortcut.Description = description;
            if (!string.IsNullOrWhiteSpace(iconLocation))
            {
                shortcut.IconLocation = iconLocation;
            }
            shortcut.Save();
        }
        finally
        {
            if (shortcutObj is not null && Marshal.IsComObject(shortcutObj))
            {
                Marshal.ReleaseComObject(shortcutObj);
            }

            if (shellObj is not null && Marshal.IsComObject(shellObj))
            {
                Marshal.ReleaseComObject(shellObj);
            }
        }
    }

    public void DeleteShortcut(string shortcutPath)
    {
        if (File.Exists(shortcutPath))
        {
            File.Delete(shortcutPath);
        }
    }

    public bool Exists(string shortcutPath) => File.Exists(shortcutPath);
}

public sealed class ShortcutService
{
    private const string ShortcutFileName = "TaskbarGhost.lnk";
    private const string ShortcutDescription = "TaskbarGhost - Windows 任务栏图标与窗口显示管理工具";

    private readonly IShortcutFileWriter _writer;
    private readonly Func<string?> _getExecutablePath;
    private readonly string _desktopDirectory;
    private readonly string _startMenuDirectory;

    public ShortcutService()
        : this(
            new WindowsShellShortcutWriter(),
            static () => Environment.ProcessPath,
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs)))
    {
    }

    internal ShortcutService(
        IShortcutFileWriter writer,
        Func<string?> getExecutablePath,
        string desktopDirectory,
        string startMenuDirectory)
    {
        _writer = writer ?? throw new ArgumentNullException(nameof(writer));
        _getExecutablePath = getExecutablePath ?? throw new ArgumentNullException(nameof(getExecutablePath));
        _desktopDirectory = desktopDirectory ?? throw new ArgumentNullException(nameof(desktopDirectory));
        _startMenuDirectory = startMenuDirectory ?? throw new ArgumentNullException(nameof(startMenuDirectory));
    }

    public string DesktopShortcutPath => Path.Combine(_desktopDirectory, ShortcutFileName);

    public string StartMenuShortcutPath => Path.Combine(_startMenuDirectory, ShortcutFileName);

    public bool HasDesktopShortcut() => _writer.Exists(DesktopShortcutPath);

    public bool HasStartMenuShortcut() => _writer.Exists(StartMenuShortcutPath);

    public bool CreateDesktopShortcut(out string message) =>
        CreateShortcutCore(DesktopShortcutPath, "桌面", out message);

    public bool RemoveDesktopShortcut(out string message) =>
        RemoveShortcutCore(DesktopShortcutPath, "桌面", out message);

    public bool CreateStartMenuShortcut(out string message) =>
        CreateShortcutCore(StartMenuShortcutPath, "开始菜单", out message);

    public bool RemoveStartMenuShortcut(out string message) =>
        RemoveShortcutCore(StartMenuShortcutPath, "开始菜单", out message);

    private bool CreateShortcutCore(string shortcutPath, string locationLabel, out string message)
    {
        try
        {
            var executablePath = _getExecutablePath();
            if (string.IsNullOrWhiteSpace(executablePath) || !File.Exists(executablePath))
            {
                message = $"未找到有效的可执行文件路径，无法创建{locationLabel}快捷方式。";
                return false;
            }

            var workingDir = Path.GetDirectoryName(executablePath) ?? string.Empty;
            _writer.CreateShortcut(
                shortcutPath,
                executablePath,
                workingDir,
                ShortcutDescription,
                $"{executablePath},0");

            message = $"已创建{locationLabel}快捷方式：{shortcutPath}";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException or InvalidOperationException)
        {
            message = $"创建{locationLabel}快捷方式失败：{ex.Message}";
            return false;
        }
    }

    private bool RemoveShortcutCore(string shortcutPath, string locationLabel, out string message)
    {
        try
        {
            _writer.DeleteShortcut(shortcutPath);
            message = $"已移除{locationLabel}快捷方式。";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            message = $"移除{locationLabel}快捷方式失败：{ex.Message}";
            return false;
        }
    }
}
