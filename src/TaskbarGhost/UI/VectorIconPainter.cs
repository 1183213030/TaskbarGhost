using System.Drawing.Drawing2D;

namespace TaskbarGhost.UI;

internal enum VectorIconKind
{
    None = 0,
    AppWindow,
    Sliders,
    EyeOff,
    Settings,
    Refresh,
    RotateCcw,
    Plus,
    Edit,
    Trash,
    Play,
    Search,
    ShieldCheck,
    ExternalLink
}

internal static class VectorIconPainter
{
    public static void DrawIcon(Graphics g, VectorIconKind kind, RectangleF bounds, Color color, float strokeWidth = 1.6f)
    {
        if (kind == VectorIconKind.None)
        {
            return;
        }

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var pen = new Pen(color, strokeWidth)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };

        var x = bounds.X;
        var y = bounds.Y;
        var w = bounds.Width;
        var h = bounds.Height;

        switch (kind)
        {
            case VectorIconKind.AppWindow:
                DrawRoundedRect(g, pen, x + 1, y + 2, w - 2, h - 4, 2.5f);
                g.DrawLine(pen, x + 1.5f, y + h * 0.36f, x + w - 1.5f, y + h * 0.36f);
                g.DrawLine(pen, x + w * 0.28f, y + h * 0.24f, x + w * 0.28f + 0.5f, y + h * 0.24f);
                g.DrawLine(pen, x + w * 0.48f, y + h * 0.24f, x + w * 0.48f + 0.5f, y + h * 0.24f);
                break;

            case VectorIconKind.Sliders:
                g.DrawLine(pen, x + 2, y + h * 0.25f, x + w - 2, y + h * 0.25f);
                g.DrawLine(pen, x + 2, y + h * 0.5f, x + w - 2, y + h * 0.5f);
                g.DrawLine(pen, x + 2, y + h * 0.75f, x + w - 2, y + h * 0.75f);
                g.DrawEllipse(pen, x + w * 0.25f, y + h * 0.25f - 2.2f, 4.4f, 4.4f);
                g.DrawEllipse(pen, x + w * 0.62f, y + h * 0.5f - 2.2f, 4.4f, 4.4f);
                g.DrawEllipse(pen, x + w * 0.35f, y + h * 0.75f - 2.2f, 4.4f, 4.4f);
                break;

            case VectorIconKind.EyeOff:
                g.DrawArc(pen, x + 1, y + h * 0.24f, w - 2, h * 0.52f, 190, 160);
                g.DrawArc(pen, x + 1, y + h * 0.24f, w - 2, h * 0.52f, 10, 160);
                g.DrawEllipse(pen, x + w * 0.38f, y + h * 0.38f, w * 0.24f, h * 0.24f);
                g.DrawLine(pen, x + 2, y + 2, x + w - 2, y + h - 2);
                break;

            case VectorIconKind.Settings:
                g.DrawEllipse(pen, x + w * 0.33f, y + h * 0.33f, w * 0.34f, h * 0.34f);
                g.DrawEllipse(pen, x + w * 0.14f, y + h * 0.14f, w * 0.72f, h * 0.72f);
                g.DrawLine(pen, x + w * 0.5f, y + 1, x + w * 0.5f, y + 3);
                g.DrawLine(pen, x + w * 0.5f, y + h - 3, x + w * 0.5f, y + h - 1);
                g.DrawLine(pen, x + 1, y + h * 0.5f, x + 3, y + h * 0.5f);
                g.DrawLine(pen, x + w - 3, y + h * 0.5f, x + w - 1, y + h * 0.5f);
                break;

            case VectorIconKind.Refresh:
                g.DrawArc(pen, x + 2, y + 2, w - 4, h - 4, 30, 290);
                g.DrawLine(pen, x + w - 3, y + 2.5f, x + w - 3, y + 6.5f);
                g.DrawLine(pen, x + w - 7, y + 6.5f, x + w - 3, y + 6.5f);
                break;

            case VectorIconKind.RotateCcw:
                g.DrawArc(pen, x + 2, y + 2, w - 4, h - 4, -140, 290);
                g.DrawLine(pen, x + 3, y + 2.5f, x + 3, y + 6.5f);
                g.DrawLine(pen, x + 3, y + 6.5f, x + 7, y + 6.5f);
                break;

            case VectorIconKind.Plus:
                g.DrawLine(pen, x + w * 0.5f, y + 3, x + w * 0.5f, y + h - 3);
                g.DrawLine(pen, x + 3, y + h * 0.5f, x + w - 3, y + h * 0.5f);
                break;

            case VectorIconKind.Edit:
                g.DrawLine(pen, x + 3, y + h - 3, x + w - 4, y + 4);
                g.DrawLine(pen, x + w - 6, y + 2, x + w - 2, y + 6);
                g.DrawLine(pen, x + 2, y + h - 2, x + 5, y + h - 2.5f);
                break;

            case VectorIconKind.Trash:
                g.DrawLine(pen, x + 2.5f, y + 4, x + w - 2.5f, y + 4);
                g.DrawLine(pen, x + w * 0.36f, y + 2, x + w * 0.64f, y + 2);
                g.DrawRectangle(pen, x + 4, y + 4, w - 8, h - 6.5f);
                g.DrawLine(pen, x + w * 0.42f, y + 6.5f, x + w * 0.42f, y + h - 4.5f);
                g.DrawLine(pen, x + w * 0.58f, y + 6.5f, x + w * 0.58f, y + h - 4.5f);
                break;

            case VectorIconKind.Play:
                var triangle = new[]
                {
                    new PointF(x + 4, y + 2.5f),
                    new PointF(x + w - 3, y + h * 0.5f),
                    new PointF(x + 4, y + h - 2.5f)
                };
                g.DrawPolygon(pen, triangle);
                break;

            case VectorIconKind.Search:
                g.DrawEllipse(pen, x + 2, y + 2, w * 0.58f, h * 0.58f);
                g.DrawLine(pen, x + w * 0.68f, y + h * 0.68f, x + w - 2, y + h - 2);
                break;

            case VectorIconKind.ShieldCheck:
                var shield = new[]
                {
                    new PointF(x + w * 0.5f, y + 1.5f),
                    new PointF(x + w - 2.5f, y + h * 0.25f),
                    new PointF(x + w - 3, y + h * 0.62f),
                    new PointF(x + w * 0.5f, y + h - 1.5f),
                    new PointF(x + 3, y + h * 0.62f),
                    new PointF(x + 2.5f, y + h * 0.25f)
                };
                g.DrawPolygon(pen, shield);
                g.DrawLine(pen, x + w * 0.34f, y + h * 0.52f, x + w * 0.47f, y + h * 0.64f);
                g.DrawLine(pen, x + w * 0.47f, y + h * 0.64f, x + w * 0.68f, y + h * 0.4f);
                break;

            case VectorIconKind.ExternalLink:
                g.DrawLine(pen, x + w * 0.55f, y + 2.5f, x + w - 2.5f, y + 2.5f);
                g.DrawLine(pen, x + w - 2.5f, y + 2.5f, x + w - 2.5f, y + h * 0.45f);
                g.DrawLine(pen, x + w * 0.45f, y + h * 0.55f, x + w - 2.5f, y + 2.5f);
                g.DrawLine(pen, x + 2.5f, y + h * 0.35f, x + 2.5f, y + h - 2.5f);
                g.DrawLine(pen, x + 2.5f, y + h - 2.5f, x + w * 0.65f, y + h - 2.5f);
                break;
        }

        g.Restore(state);
    }

    internal static GraphicsPath CreateRoundedPath(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var diameter = Math.Min(radius * 2f, Math.Min(rect.Width, rect.Height));
        if (diameter <= 0.1f)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void DrawRoundedRect(Graphics g, Pen pen, float x, float y, float w, float h, float r)
    {
        using var path = CreateRoundedPath(new RectangleF(x, y, w, h), r);
        g.DrawPath(pen, path);
    }
}
