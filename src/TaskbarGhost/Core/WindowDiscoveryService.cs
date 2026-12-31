using System.Diagnostics;
using System.Text;
using TaskbarGhost.Models;
using TaskbarGhost.Native;

namespace TaskbarGhost.Core;

public sealed class WindowDiscoveryService
{
    private const int TextCapacity = 1024;
    private readonly uint _currentProcessId = (uint)Environment.ProcessId;

    public IReadOnlyList<WindowInfo> DiscoverWindows()
    {
        var windows = new List<WindowInfo>();
        NativeMethods.EnumWindows((windowHandle, _) =>
        {
            if (!NativeMethods.IsWindow(windowHandle) || !NativeMethods.IsWindowVisible(windowHandle))
            {
                return true;
            }

            NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
            if (processId == 0 || processId == _currentProcessId)
            {
                return true;
            }

            var title = ReadWindowText(windowHandle);
            if (string.IsNullOrWhiteSpace(title))
            {
                return true;
            }

            var processInfo = TryReadProcess(processId);
            if (processInfo is null)
            {
                return true;
            }

            windows.Add(new WindowInfo(
                windowHandle,
                processId,
                processInfo.Value.ProcessName,
                processInfo.Value.ExecutablePath,
                title,
                ReadClassName(windowHandle)));
            return true;
        }, nint.Zero);

        return windows;
    }

    private static string ReadWindowText(nint windowHandle)
    {
        var text = new StringBuilder(TextCapacity);
        NativeMethods.GetWindowText(windowHandle, text, text.Capacity);
        return text.ToString();
    }

    private static string ReadClassName(nint windowHandle)
    {
        var className = new StringBuilder(TextCapacity);
        NativeMethods.GetClassName(windowHandle, className, className.Capacity);
        return className.ToString();
    }

    private static (string ProcessName, string ExecutablePath)? TryReadProcess(uint processId)
    {
        try
        {
            using var process = Process.GetProcessById(checked((int)processId));
            var processName = process.ProcessName;
            var executablePath = process.MainModule?.FileName ?? string.Empty;
            return (processName, executablePath);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException or OverflowException)
        {
            return null;
        }
    }
}
