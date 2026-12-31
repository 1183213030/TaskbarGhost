using System.Runtime.InteropServices;
using TaskbarGhost.Models;

namespace TaskbarGhost.Native;

[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
    public int X;
    public int Y;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeRect
{
    public int Left;
    public int Top;
    public int Right;
    public int Bottom;
}

[StructLayout(LayoutKind.Sequential)]
internal struct NativeWindowPlacement
{
    public int Length;
    public int Flags;
    public int ShowCmd;
    public NativePoint MinPosition;
    public NativePoint MaxPosition;
    public NativeRect NormalPosition;

    public static NativeWindowPlacement Create() => new()
    {
        Length = Marshal.SizeOf<NativeWindowPlacement>()
    };

    public WindowPlacementSnapshot ToSnapshot() => new(
        Flags,
        ShowCmd,
        MinPosition.X,
        MinPosition.Y,
        MaxPosition.X,
        MaxPosition.Y,
        NormalPosition.Left,
        NormalPosition.Top,
        NormalPosition.Right,
        NormalPosition.Bottom);

    public static NativeWindowPlacement FromSnapshot(WindowPlacementSnapshot snapshot, int? overrideShowCmd = null) => new()
    {
        Length = Marshal.SizeOf<NativeWindowPlacement>(),
        Flags = snapshot.Flags,
        ShowCmd = overrideShowCmd ?? snapshot.ShowCmd,
        MinPosition = new NativePoint { X = snapshot.MinPositionX, Y = snapshot.MinPositionY },
        MaxPosition = new NativePoint { X = snapshot.MaxPositionX, Y = snapshot.MaxPositionY },
        NormalPosition = new NativeRect
        {
            Left = snapshot.NormalLeft,
            Top = snapshot.NormalTop,
            Right = snapshot.NormalRight,
            Bottom = snapshot.NormalBottom
        }
    };
}

public interface IWindowVisibilityClient
{
    bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement);
    bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null);
    bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error);
    bool SetForegroundWindow(nint windowHandle);
    bool IsWindowVisible(nint windowHandle);
    bool IsIconic(nint windowHandle);
}

public sealed class Win32WindowVisibilityClient : IWindowVisibilityClient
{
    public bool TryGetWindowPlacement(nint windowHandle, out WindowPlacementSnapshot? placement)
    {
        var nativePlacement = NativeWindowPlacement.Create();
        if (NativeMethods.GetWindowPlacement(windowHandle, ref nativePlacement))
        {
            placement = nativePlacement.ToSnapshot();
            return true;
        }

        placement = null;
        return false;
    }

    public bool SetWindowPlacement(nint windowHandle, WindowPlacementSnapshot placement, int? overrideShowCmd = null)
    {
        var nativePlacement = NativeWindowPlacement.FromSnapshot(placement, overrideShowCmd);
        return NativeMethods.SetWindowPlacement(windowHandle, ref nativePlacement);
    }

    public bool ShowWindow(nint windowHandle, int commandShow, out int lastWin32Error)
    {
        var result = NativeMethods.ShowWindow(windowHandle, commandShow);
        lastWin32Error = Marshal.GetLastWin32Error();
        return result;
    }

    public bool SetForegroundWindow(nint windowHandle) =>
        NativeMethods.SetForegroundWindow(windowHandle);

    public bool IsWindowVisible(nint windowHandle) =>
        windowHandle != nint.Zero && NativeMethods.IsWindowVisible(windowHandle);

    public bool IsIconic(nint windowHandle) =>
        windowHandle != nint.Zero && NativeMethods.IsIconic(windowHandle);
}
