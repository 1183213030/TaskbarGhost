namespace TaskbarGhost.UI;

internal static class UiTheme
{
    public static readonly Color SidebarBackground = Color.FromArgb(236, 238, 242);
    public static readonly Color SidebarActivePill = Color.FromArgb(223, 228, 237);
    public static readonly Color SidebarHoverPill = Color.FromArgb(229, 233, 240);
    public static readonly Color CanvasBackground = Color.FromArgb(245, 246, 248);
    public static readonly Color CardBackground = Color.White;
    public static readonly Color CardBorder = Color.FromArgb(229, 231, 235);
    public static readonly Color SubtleSurface = Color.FromArgb(249, 250, 251);

    public static readonly Color AccentBlue = Color.FromArgb(22, 119, 255);
    public static readonly Color AccentBlueHover = Color.FromArgb(9, 88, 217);
    public static readonly Color AccentSoftBlue = Color.FromArgb(235, 244, 255);

    public static readonly Color SuccessGreen = Color.FromArgb(34, 197, 94);
    public static readonly Color SuccessSoftGreen = Color.FromArgb(236, 253, 245);
    public static readonly Color WarningAmber = Color.FromArgb(245, 158, 11);
    public static readonly Color WarningSoftAmber = Color.FromArgb(255, 251, 235);
    public static readonly Color DangerRed = Color.FromArgb(220, 38, 38);
    public static readonly Color DangerSoftRed = Color.FromArgb(254, 242, 242);

    public static readonly Color TextPrimary = Color.FromArgb(17, 24, 39);
    public static readonly Color TextSecondary = Color.FromArgb(107, 114, 128);
    public static readonly Color TextMuted = Color.FromArgb(156, 163, 175);
    public static readonly Color ToggleOffTrack = Color.FromArgb(209, 213, 219);

    public static Font CreateFont(float size, FontStyle style = FontStyle.Regular) =>
        new("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
}
