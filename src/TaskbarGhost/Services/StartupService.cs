using Microsoft.Win32;

namespace TaskbarGhost.Services;

public interface IStartupRegistryAdapter
{
    string? ReadValue(string valueName);
    void WriteValue(string valueName, string value);
    void DeleteValue(string valueName);
}

internal sealed class CurrentUserRunRegistryAdapter : IStartupRegistryAdapter
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public string? ReadValue(string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: false);
        return key?.GetValue(valueName) as string;
    }

    public void WriteValue(string valueName, string value)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunSubKeyPath, writable: true);
        key.SetValue(valueName, value, RegistryValueKind.String);
    }

    public void DeleteValue(string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}

public sealed class StartupService
{
    private const string AppValueName = "TaskbarGhost";
    private readonly IStartupRegistryAdapter _registryAdapter;
    private readonly Func<string?> _getExecutablePath;

    public StartupService()
        : this(new CurrentUserRunRegistryAdapter(), static () => Environment.ProcessPath)
    {
    }

    internal StartupService(IStartupRegistryAdapter registryAdapter, Func<string?> getExecutablePath)
    {
        _registryAdapter = registryAdapter ?? throw new ArgumentNullException(nameof(registryAdapter));
        _getExecutablePath = getExecutablePath ?? throw new ArgumentNullException(nameof(getExecutablePath));
    }

    public bool IsEnabled()
    {
        try
        {
            var value = _registryAdapter.ReadValue(AppValueName);
            return !string.IsNullOrWhiteSpace(value);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return false;
        }
    }

    public bool SetEnabled(bool enable, out string message)
    {
        try
        {
            if (enable)
            {
                var executablePath = _getExecutablePath();
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    message = "无法获取当前可执行文件路径，未修改自启动项。";
                    return false;
                }

                _registryAdapter.WriteValue(AppValueName, $"\"{executablePath}\"");
                message = "已启用当前用户开机自启动（仅写入 HKCU Run）。";
                return true;
            }

            _registryAdapter.DeleteValue(AppValueName);
            message = "已关闭开机自启动。";
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            message = $"修改开机自启动失败：{ex.Message}";
            return false;
        }
    }
}
