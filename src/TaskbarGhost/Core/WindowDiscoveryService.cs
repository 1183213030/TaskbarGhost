using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using TaskbarGhost.Models;
using TaskbarGhost.Native;

namespace TaskbarGhost.Core;

public sealed class WindowDiscoveryService
{
    private const int ClassNameCapacity = 256;
    private const int ExecutablePathCapacity = 1024;

    private static readonly HashSet<string> ExcludedShellClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd"
    };

    private readonly uint _currentProcessId;
    private readonly IBrowserTabInspector _browserTabInspector;

    public WindowDiscoveryService()
        : this((uint)Environment.ProcessId, new BrowserTabInspector())
    {
    }

    internal WindowDiscoveryService(uint currentProcessId, IBrowserTabInspector? browserTabInspector = null)
    {
        _currentProcessId = currentProcessId;
        _browserTabInspector = browserTabInspector ?? new BrowserTabInspector();
    }

    public WindowInfo? TryGetForegroundWindow()
    {
        var foregroundHandle = NativeMethods.GetForegroundWindow();
        if (foregroundHandle == nint.Zero)
        {
            return null;
        }

        return TryInspectWindow(foregroundHandle, NativeMethods.GetShellWindow(), forceRefreshBrowserTabs: false);
    }

    public IReadOnlyList<WindowInfo> DiscoverWindows(bool forceRefreshBrowserTabs = false)
    {
        var windows = new List<WindowInfo>();
        var shellWindow = NativeMethods.GetShellWindow();

        NativeMethods.EnumWindows((windowHandle, _) =>
        {
            var info = TryInspectWindow(windowHandle, shellWindow, forceRefreshBrowserTabs);
            if (info is not null)
            {
                windows.Add(info);
            }

            return true;
        }, nint.Zero);

        _browserTabInspector.PruneCache(windows.Select(static w => w.Handle));

        windows.Sort(static (left, right) =>
        {
            var processComparison = StringComparer.OrdinalIgnoreCase.Compare(left.ProcessName, right.ProcessName);
            if (processComparison != 0)
            {
                return processComparison;
            }

            var profileComparison = StringComparer.OrdinalIgnoreCase.Compare(left.ProfileName, right.ProfileName);
            if (profileComparison != 0)
            {
                return profileComparison;
            }

            var titleComparison = StringComparer.OrdinalIgnoreCase.Compare(left.Title, right.Title);
            return titleComparison != 0 ? titleComparison : left.Handle.CompareTo(right.Handle);
        });

        return windows;
    }

    private WindowInfo? TryInspectWindow(nint windowHandle, nint shellWindow, bool forceRefreshBrowserTabs)
    {
        if (windowHandle == nint.Zero ||
            windowHandle == shellWindow ||
            !NativeMethods.IsWindow(windowHandle) ||
            !NativeMethods.IsWindowVisible(windowHandle))
        {
            return null;
        }

        NativeMethods.GetWindowThreadProcessId(windowHandle, out var processId);
        var title = ReadWindowText(windowHandle);
        var className = ReadClassName(windowHandle);
        var extendedStyle = NativeMethods.GetWindowLongPtr(windowHandle, NativeConstants.GwlExStyle).ToInt64();
        var ownerHandle = NativeMethods.GetWindow(windowHandle, NativeConstants.GwOwner);
        var isCloaked = IsWindowCloaked(windowHandle);

        if (!ShouldIncludeWindow(
                windowHandle,
                shellWindow,
                processId,
                _currentProcessId,
                title,
                className,
                extendedStyle,
                ownerHandle,
                isCloaked))
        {
            return null;
        }

        var processInfo = TryReadProcess(processId);
        if (processInfo is null)
        {
            return null;
        }

        BrowserWindowDetails? browserDetails = null;
        if (_browserTabInspector.IsSupportedBrowser(processInfo.Value.ProcessName))
        {
            var inspected = _browserTabInspector.Inspect(
                windowHandle,
                processInfo.Value.ProcessName,
                title,
                forceRefreshBrowserTabs);
            if (inspected.HasDetails)
            {
                browserDetails = inspected;
            }
        }

        return new WindowInfo(
            windowHandle,
            processId,
            processInfo.Value.ProcessName,
            processInfo.Value.ExecutablePath,
            title,
            className,
            browserDetails);
    }

    internal static bool ShouldIncludeWindow(
        nint windowHandle,
        nint shellWindow,
        uint processId,
        uint currentProcessId,
        string title,
        string className,
        long extendedStyle,
        nint ownerHandle,
        bool isCloaked)
    {
        if (windowHandle == nint.Zero || (shellWindow != nint.Zero && windowHandle == shellWindow))
        {
            return false;
        }

        if (processId == 0 || processId == currentProcessId)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        if (isCloaked)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(className) && ExcludedShellClasses.Contains(className))
        {
            return false;
        }

        var isAppWindow = (extendedStyle & NativeConstants.WsExAppWindow) != 0;
        if (!isAppWindow)
        {
            var isToolWindow = (extendedStyle & NativeConstants.WsExToolWindow) != 0;
            if (isToolWindow || ownerHandle != nint.Zero)
            {
                return false;
            }
        }

        return true;
    }

    internal static (string ProcessName, string ExecutablePath)? ResolveProcessIdentity(
        Func<string> readProcessName,
        Func<string?> readExecutablePath)
    {
        string processName;
        try
        {
            processName = readProcessName();
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException or OverflowException)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(processName))
        {
            return null;
        }

        string executablePath;
        try
        {
            executablePath = readExecutablePath() ?? string.Empty;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            executablePath = string.Empty;
        }

        return (processName, executablePath);
    }

    private static string ReadWindowText(nint windowHandle)
    {
        var length = NativeMethods.GetWindowTextLength(windowHandle);
        if (length <= 0)
        {
            return string.Empty;
        }

        var text = new StringBuilder(length + 1);
        NativeMethods.GetWindowText(windowHandle, text, text.Capacity);
        return text.ToString();
    }

    private static string ReadClassName(nint windowHandle)
    {
        var className = new StringBuilder(ClassNameCapacity);
        NativeMethods.GetClassName(windowHandle, className, className.Capacity);
        return className.ToString();
    }

    private static bool IsWindowCloaked(nint windowHandle)
    {
        var result = NativeMethods.DwmGetWindowAttribute(
            windowHandle,
            NativeConstants.DwmwaCloaked,
            out var cloaked,
            sizeof(int));

        return result == 0 && cloaked != 0;
    }

    private static (string ProcessName, string ExecutablePath)? TryReadProcess(uint processId)
    {
        Process? process = null;
        try
        {
            process = Process.GetProcessById(checked((int)processId));
            var capturedProcess = process;
            return ResolveProcessIdentity(
                () => capturedProcess.ProcessName,
                () => TryQueryExecutablePath(processId, capturedProcess));
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            return null;
        }
        finally
        {
            process?.Dispose();
        }
    }

    private static string TryQueryExecutablePath(uint processId, Process process)
    {
        var processHandle = NativeMethods.OpenProcess(
            NativeConstants.ProcessQueryLimitedInformation,
            false,
            processId);

        if (processHandle != nint.Zero)
        {
            try
            {
                uint size = ExecutablePathCapacity;
                var buffer = new StringBuilder((int)size);
                if (NativeMethods.QueryFullProcessImageName(processHandle, 0, buffer, ref size) && size > 0)
                {
                    return buffer.ToString();
                }
            }
            finally
            {
                NativeMethods.CloseHandle(processHandle);
            }
        }

        try
        {
            return process.MainModule?.FileName ?? string.Empty;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return string.Empty;
        }
    }
}
