namespace TaskbarGhost.Native;

internal static class NativeConstants
{
    internal const int GwlExStyle = -20;
    internal const uint GwOwner = 4;

    internal const long WsExToolWindow = 0x00000080L;
    internal const long WsExAppWindow = 0x00040000L;

    internal const int DwmwaCloaked = 14;

    internal const uint ProcessQueryLimitedInformation = 0x1000;
}
