using TaskbarGhost.Native;

namespace TaskbarGhost.Core;

public interface IWindowInspector
{
    bool IsWindow(nint windowHandle);
    bool IsWindowVisible(nint windowHandle);
    bool TryGetProcessId(nint windowHandle, out uint processId);
}

public sealed class Win32WindowInspector : IWindowInspector
{
    public bool IsWindow(nint windowHandle) =>
        windowHandle != nint.Zero && NativeMethods.IsWindow(windowHandle);

    public bool IsWindowVisible(nint windowHandle) =>
        windowHandle != nint.Zero && NativeMethods.IsWindowVisible(windowHandle);

    public bool TryGetProcessId(nint windowHandle, out uint processId)
    {
        processId = 0;
        if (windowHandle == nint.Zero || !NativeMethods.IsWindow(windowHandle))
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(windowHandle, out processId);
        return processId != 0;
    }
}
