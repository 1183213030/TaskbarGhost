namespace TaskbarGhost.Native;

internal static class NativeConstants
{
    internal const int GwlExStyle = -20;
    internal const uint GwOwner = 4;

    internal const long WsExToolWindow = 0x00000080L;
    internal const long WsExAppWindow = 0x00040000L;

    internal const int DwmwaCloaked = 14;

    internal const uint ProcessQueryLimitedInformation = 0x1000;

    internal const int SwHide = 0;
    internal const int SwShowNormal = 1;
    internal const int SwShowMinimized = 2;
    internal const int SwShowMaximized = 3;
    internal const int SwShow = 5;
    internal const int SwRestore = 9;

    internal const int ErrorAccessDenied = 5;
}
