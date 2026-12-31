using System.Drawing.Drawing2D;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

internal sealed class QuickRestoreForm : Form
{
    private readonly Func<IReadOnlyList<WindowListItem>> _getManagedItems;
    private readonly Action<nint> _openOrRestoreWindow;
    private readonly Action _restoreAll;
    private readonly Action _openMainWindow;

    private readonly TextBox _searchBox;
    private readonly ListBox _listBox;
    private readonly Label _hintLabel;
    private readonly FluentPillButton _openSelectedButton;
    private readonly FluentPillButton _restoreAllButton;

    private List<WindowListItem> _allItems = new();
    private List<WindowListItem> _filteredItems = new();

    public QuickRestoreForm(
        Func<IReadOnlyList<WindowListItem>> getManagedItems,
        Action<nint> openOrRestoreWindow,
        Action restoreAll,
        Action openMainWindow)
    {
        _getManagedItems = getManagedItems ?? throw new ArgumentNullException(nameof(getManagedItems));
        _openOrRestoreWindow = openOrRestoreWindow ?? throw new ArgumentNullException(nameof(openOrRestoreWindow));
        _restoreAll = restoreAll ?? throw new ArgumentNullException(nameof(restoreAll));
        _openMainWindow = openMainWindow ?? throw new ArgumentNullException(nameof(openMainWindow));

        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = UiTheme.CardBackground;
        Font = UiTheme.CreateFont(9F);
        Size = new Size(600, 404);
        DoubleBuffered = true;
        KeyPreview = true;

        var titleLabel = new Label
        {
            Text = "快速打开隐藏 / 受控窗口",
            Font = UiTheme.CreateFont(11F, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(20, 16),
            AutoSize = true
        };

        var escHint = new Label
        {
            Text = "Enter 打开 · Esc 关闭",
            Font = UiTheme.CreateFont(8.2F),
            ForeColor = UiTheme.TextMuted,
            Location = new Point(458, 19),
            AutoSize = true
        };

        _searchBox = new TextBox
        {
            Location = new Point(20, 48),
            Size = new Size(560, 28),
            BorderStyle = BorderStyle.FixedSingle,
            Font = UiTheme.CreateFont(9.5F),
            PlaceholderText = "输入窗口标题、进程名、浏览器配置或标签页关键词..."
        };
        _searchBox.TextChanged += (_, _) => ApplyFilter();
        _searchBox.KeyDown += SearchBox_KeyDown;

        _listBox = new ListBox
        {
            Location = new Point(20, 86),
            Size = new Size(560, 242),
            BorderStyle = BorderStyle.FixedSingle,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 46,
            IntegralHeight = false,
            BackColor = UiTheme.CardBackground
        };
        _listBox.DrawItem += ListBox_DrawItem;
        _listBox.DoubleClick += (_, _) => OpenSelectedItem();
        _listBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OpenSelectedItem();
            }
        };

        _hintLabel = new Label
        {
            Location = new Point(20, 336),
            Size = new Size(250, 20),
            Font = UiTheme.CreateFont(8.2F),
            ForeColor = UiTheme.TextSecondary,
            Text = string.Empty
        };

        _openSelectedButton = new FluentPillButton
        {
            Text = "恢复并打开",
            Variant = PillButtonVariant.Primary,
            Location = new Point(276, 356),
            Size = new Size(106, 34),
            CornerRadius = 10
        };
        _openSelectedButton.Click += (_, _) => OpenSelectedItem();

        _restoreAllButton = new FluentPillButton
        {
            Text = "恢复全部",
            Variant = PillButtonVariant.Secondary,
            Location = new Point(390, 356),
            Size = new Size(92, 34),
            CornerRadius = 10
        };
        _restoreAllButton.Click += (_, _) =>
        {
            Hide();
            _restoreAll();
        };

        var openMainButton = new FluentPillButton
        {
            Text = "打开主界面",
            Variant = PillButtonVariant.Secondary,
            Location = new Point(490, 356),
            Size = new Size(90, 34),
            CornerRadius = 10
        };
        openMainButton.Click += (_, _) =>
        {
            Hide();
            _openMainWindow();
        };

        Controls.AddRange(new Control[]
        {
            titleLabel, escHint, _searchBox, _listBox,
            _hintLabel, _openSelectedButton, _restoreAllButton, openMainButton
        });

        Deactivate += (_, _) =>
        {
            if (Visible)
            {
                Hide();
            }
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(UiTheme.AccentBlue, 1.5f);
        e.Graphics.DrawRectangle(pen, 0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Hide();
            return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    public void ShowAndRefresh()
    {
        _allItems = _getManagedItems().ToList();
        _searchBox.Text = string.Empty;
        ApplyFilter();

        if (!Visible)
        {
            CenterToScreen();
            Show();
        }

        Activate();
        _searchBox.Focus();
    }

    internal int DisplayedItemCount => _filteredItems.Count;

    private void ApplyFilter()
    {
        var query = _searchBox.Text.Trim();
        IEnumerable<WindowListItem> source = _allItems;

        if (!string.IsNullOrWhiteSpace(query))
        {
            source = source.Where(i =>
                i.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.ProfileName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.ActiveUrl.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                i.BrowserTabs.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase)));
        }

        _filteredItems = source.ToList();
        _listBox.BeginUpdate();
        _listBox.Items.Clear();
        foreach (var item in _filteredItems)
        {
            _listBox.Items.Add(item);
        }

        if (_filteredItems.Count > 0)
        {
            _listBox.SelectedIndex = 0;
        }
        _listBox.EndUpdate();

        _openSelectedButton.Enabled = _filteredItems.Count > 0;
        _restoreAllButton.Enabled = _allItems.Count > 0;
        _hintLabel.Text = _allItems.Count == 0
            ? "当前暂无已隐藏或隐藏任务栏的窗口。"
            : $"共 {_allItems.Count} 个受控窗口（匹配 {_filteredItems.Count} 个）";
    }

    private void SearchBox_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Down && _listBox.Items.Count > 0)
        {
            e.Handled = true;
            _listBox.SelectedIndex = Math.Min(_listBox.Items.Count - 1, _listBox.SelectedIndex + 1);
        }
        else if (e.KeyCode == Keys.Up && _listBox.Items.Count > 0)
        {
            e.Handled = true;
            _listBox.SelectedIndex = Math.Max(0, _listBox.SelectedIndex - 1);
        }
        else if (e.KeyCode == Keys.Enter)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            OpenSelectedItem();
        }
    }

    private void OpenSelectedItem()
    {
        if (_listBox.SelectedItem is not WindowListItem selected)
        {
            return;
        }

        Hide();
        _openOrRestoreWindow(selected.Handle);
    }

    private void ListBox_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _listBox.Items.Count)
        {
            return;
        }

        var item = (WindowListItem)_listBox.Items[e.Index];
        var isSelected = (e.State & DrawItemState.Selected) != 0;

        using var bg = new SolidBrush(isSelected ? UiTheme.AccentSoftBlue : UiTheme.CardBackground);
        e.Graphics.FillRectangle(bg, e.Bounds);

        var statusText = item.DisplayMode == WindowDisplayMode.HideWindow ? "已隐藏窗口" : "仅隐藏任务栏";
        var statusColor = item.DisplayMode == WindowDisplayMode.HideWindow ? UiTheme.WarningAmber : UiTheme.AccentBlue;

        var profilePrefix = string.IsNullOrWhiteSpace(item.ProfileName) ? string.Empty : $"[{item.ProfileName}] ";
        var primaryText = $"{profilePrefix}{item.Title}";
        var secondaryText = item.HasBrowserDetails
            ? $"{item.ProcessName} · {item.BrowserSummaryText}"
            : $"{item.ProcessName} · {item.HandleHex} · PID {item.ProcessId}";

        var badgeWidth = 90;
        var primaryRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - badgeWidth - 20, 20);
        var secondaryRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 24, e.Bounds.Width - badgeWidth - 20, 18);
        var badgeRect = new Rectangle(e.Bounds.Right - badgeWidth - 8, e.Bounds.Y + 12, badgeWidth, 22);

        using var primaryFont = UiTheme.CreateFont(9F, FontStyle.Bold);
        using var secondaryFont = UiTheme.CreateFont(8F);
        TextRenderer.DrawText(e.Graphics, primaryText, primaryFont, primaryRect, UiTheme.TextPrimary, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, secondaryText, secondaryFont, secondaryRect, UiTheme.TextSecondary, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, statusText, secondaryFont, badgeRect, statusColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        using var sep = new Pen(UiTheme.CardBorder, 1f);
        e.Graphics.DrawLine(sep, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
    }
}
