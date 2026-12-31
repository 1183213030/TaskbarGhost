using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace TaskbarGhost.UI;

internal sealed class RoundedCardPanel : Panel
{
    public RoundedCardPanel()
    {
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        Padding = new Padding(16);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = UiTheme.CardBackground;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = UiTheme.CardBorder;

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = VectorIconPainter.CreateRoundedPath(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var border = new Pen(BorderColor, 1f);

        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        Invalidate();
    }
}

internal enum PillButtonVariant
{
    Secondary,
    Primary,
    Danger,
    Ghost
}

internal sealed class FluentPillButton : Control
{
    private bool _hovered;
    private bool _pressed;
    private PillButtonVariant _variant = PillButtonVariant.Secondary;
    private VectorIconKind _icon = VectorIconKind.None;

    public FluentPillButton()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = UiTheme.CreateFont(9F);
        Size = new Size(104, 34);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PillButtonVariant Variant
    {
        get => _variant;
        set
        {
            _variant = value;
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VectorIconKind IconKind
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CornerRadius { get; set; } = 16;

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        _pressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _pressed = false;
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

        Color fillColor;
        Color borderColor;
        Color textColor;

        if (!Enabled)
        {
            fillColor = Color.FromArgb(243, 244, 246);
            borderColor = Color.FromArgb(229, 231, 235);
            textColor = UiTheme.TextMuted;
        }
        else if (_variant == PillButtonVariant.Primary)
        {
            fillColor = _pressed ? Color.FromArgb(7, 71, 186) : _hovered ? UiTheme.AccentBlueHover : UiTheme.AccentBlue;
            borderColor = fillColor;
            textColor = Color.White;
        }
        else if (_variant == PillButtonVariant.Danger)
        {
            fillColor = _hovered ? Color.FromArgb(254, 226, 226) : UiTheme.DangerSoftRed;
            borderColor = Color.FromArgb(252, 165, 165);
            textColor = UiTheme.DangerRed;
        }
        else if (_variant == PillButtonVariant.Ghost)
        {
            fillColor = _hovered ? UiTheme.SubtleSurface : Color.Transparent;
            borderColor = Color.Transparent;
            textColor = UiTheme.TextSecondary;
        }
        else
        {
            fillColor = _hovered ? UiTheme.SubtleSurface : Color.White;
            borderColor = _hovered ? Color.FromArgb(209, 213, 219) : UiTheme.CardBorder;
            textColor = UiTheme.TextPrimary;
        }

        using var path = VectorIconPainter.CreateRoundedPath(rect, CornerRadius);
        using var fill = new SolidBrush(fillColor);
        e.Graphics.FillPath(fill, path);

        if (borderColor != Color.Transparent)
        {
            using var border = new Pen(borderColor, 1f);
            e.Graphics.DrawPath(border, path);
        }

        var hasIcon = _icon != VectorIconKind.None;
        var textSize = TextRenderer.MeasureText(e.Graphics, Text, Font, new Size(Width, Height), TextFormatFlags.NoPadding);
        var iconSize = hasIcon ? 14 : 0;
        var gap = hasIcon && !string.IsNullOrEmpty(Text) ? 6 : 0;
        var totalWidth = iconSize + gap + textSize.Width;
        var startX = Math.Max(10, (Width - totalWidth) / 2);

        if (hasIcon)
        {
            var iconRect = new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize);
            VectorIconPainter.DrawIcon(e.Graphics, _icon, iconRect, textColor, 1.5f);
            startX += iconSize + gap;
        }

        var textRect = new Rectangle(startX, 0, Math.Max(0, Width - startX - 6), Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, textRect, textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }
}

internal sealed class SidebarNavButton : Control
{
    private bool _active;
    private bool _hovered;
    private VectorIconKind _icon = VectorIconKind.AppWindow;

    public SidebarNavButton()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Font = UiTheme.CreateFont(9.5F);
        Size = new Size(164, 40);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _active;
        set
        {
            _active = value;
            Font = UiTheme.CreateFont(9.5F, value ? FontStyle.Bold : FontStyle.Regular);
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public VectorIconKind IconKind
    {
        get => _icon;
        set
        {
            _icon = value;
            Invalidate();
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new RectangleF(0, 1, Width - 1, Height - 2);

        if (_active || _hovered)
        {
            using var pill = VectorIconPainter.CreateRoundedPath(rect, 8);
            using var brush = new SolidBrush(_active ? UiTheme.SidebarActivePill : UiTheme.SidebarHoverPill);
            e.Graphics.FillPath(brush, pill);
        }

        if (_active)
        {
            using var accentPath = VectorIconPainter.CreateRoundedPath(new RectangleF(2, 9, 3.5f, Height - 18), 2);
            using var accentBrush = new SolidBrush(UiTheme.AccentBlue);
            e.Graphics.FillPath(accentBrush, accentPath);
        }

        var foreground = _active ? UiTheme.TextPrimary : UiTheme.TextSecondary;
        var iconColor = _active ? UiTheme.AccentBlue : UiTheme.TextSecondary;
        VectorIconPainter.DrawIcon(e.Graphics, _icon, new RectangleF(16, (Height - 16) / 2f, 16, 16), iconColor, 1.6f);

        var textRect = new Rectangle(42, 0, Width - 48, Height);
        TextRenderer.DrawText(e.Graphics, Text, Font, textRect, foreground, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}

internal sealed class FluentToggleSwitch : Control
{
    private bool _checked;

    public FluentToggleSwitch()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Size = new Size(44, 24);
    }

    public event EventHandler? CheckedChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Enabled)
        {
            Checked = !Checked;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var trackRect = new RectangleF(1, 1, Width - 2, Height - 2);
        var radius = trackRect.Height / 2f;

        using var trackPath = VectorIconPainter.CreateRoundedPath(trackRect, radius);
        using var trackBrush = new SolidBrush(_checked ? UiTheme.AccentBlue : UiTheme.ToggleOffTrack);
        e.Graphics.FillPath(trackBrush, trackPath);

        var thumbDiameter = trackRect.Height - 6;
        var thumbX = _checked ? trackRect.Right - thumbDiameter - 3 : trackRect.Left + 3;
        var thumbRect = new RectangleF(thumbX, trackRect.Top + 3, thumbDiameter, thumbDiameter);
        using var thumbBrush = new SolidBrush(Color.White);
        e.Graphics.FillEllipse(thumbBrush, thumbRect);
    }
}

internal sealed class DoubleBufferedDataGridView : DataGridView
{
    public DoubleBufferedDataGridView()
    {
        DoubleBuffered = true;
        BorderStyle = BorderStyle.None;
        BackgroundColor = UiTheme.CardBackground;
        GridColor = Color.FromArgb(243, 244, 246);
        CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        EnableHeadersVisualStyles = false;
        RowHeadersVisible = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        MultiSelect = false;
        ReadOnly = true;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        RowTemplate.Height = 36;

        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        ColumnHeadersHeight = 36;
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = UiTheme.SubtleSurface,
            ForeColor = UiTheme.TextSecondary,
            Font = UiTheme.CreateFont(8.5F, FontStyle.Bold),
            SelectionBackColor = UiTheme.SubtleSurface,
            SelectionForeColor = UiTheme.TextSecondary,
            Padding = new Padding(8, 0, 8, 0)
        };

        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = UiTheme.CardBackground,
            ForeColor = UiTheme.TextPrimary,
            Font = UiTheme.CreateFont(9F),
            SelectionBackColor = UiTheme.AccentSoftBlue,
            SelectionForeColor = UiTheme.TextPrimary,
            Padding = new Padding(8, 0, 8, 0)
        };
    }
}
