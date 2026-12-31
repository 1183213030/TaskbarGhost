namespace TaskbarGhost.Native;

internal static class NativeIconHelper
{
    internal static Icon CreateManagedIcon(Bitmap bitmap)
    {
        var hIcon = bitmap.GetHicon();
        try
        {
            using var temporaryIcon = Icon.FromHandle(hIcon);
            return (Icon)temporaryIcon.Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(hIcon);
        }
    }
}
