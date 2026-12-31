using System.Drawing.Drawing2D;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

public sealed class TrayContextMenu : IDisposable
{
    private const int MaxTitleLength = 40;

    private readonly Func<IReadOnlyList<WindowState>> _getHiddenWindows;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _hiddenWindowsItem;
    private readonly ToolStripMenuItem _restoreAllItem;
    private readonly Icon _trayIcon;
    private bool _disposed;

    public TrayContextMenu(Func<IReadOnlyList<WindowState>> getHiddenWindows)
    {
        _getHiddenWindows = getHiddenWindows ?? throw new ArgumentNullException(nameof(getHiddenWindows));
        _trayIcon = CreateTrayIcon();

        _menu = new ContextMenuStrip();
        _menu.Opening += (_, _) => RebuildHiddenWindowsMenu();

        var openItem = new ToolStripMenuItem("打开主界面");
        openItem.Click += (_, _) => OpenMainWindowRequested?.Invoke(this, EventArgs.Empty);

        _hiddenWindowsItem = new ToolStripMenuItem("已隐藏窗口");

        _restoreAllItem = new ToolStripMenuItem("恢复全部窗口");
        _restoreAllItem.Click += (_, _) => RestoreAllRequested?.Invoke(this, EventArgs.Empty);

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        _menu.Items.Add(openItem);
        _menu.Items.Add(_hiddenWindowsItem);
        _menu.Items.Add(_restoreAllItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "TaskbarGhost - 窗口与任务栏管理",
            ContextMenuStrip = _menu,
            Visible = false
        };
        _notifyIcon.DoubleClick += (_, _) => OpenMainWindowRequested?.Invoke(this, EventArgs.Empty);

        RebuildHiddenWindowsMenu();
    }

    public event EventHandler? OpenMainWindowRequested;
    public event EventHandler<nint>? RestoreWindowRequested;
    public event EventHandler? RestoreAllRequested;
    public event EventHandler? ExitRequested;

    public bool Visible
    {
        get => _notifyIcon.Visible;
        set
        {
            if (!_disposed)
            {
                _notifyIcon.Visible = value;
            }
        }
    }

    internal ToolStripMenuItem HiddenWindowsMenuItem => _hiddenWindowsItem;

    public void RefreshMenu(int hiddenWindowCount, int hiddenTaskbarCount)
    {
        if (_disposed)
        {
            return;
        }

        RebuildHiddenWindowsMenu();
        var tooltip = hiddenWindowCount == 0 && hiddenTaskbarCount == 0
            ? "TaskbarGhost - 运行中"
            : $"TaskbarGhost - 隐藏窗口 {hiddenWindowCount} | 隐藏任务栏 {hiddenTaskbarCount}";

        // NotifyIcon.Text limit is 63 characters on older shell contracts
        _notifyIcon.Text = tooltip.Length <= 63 ? tooltip : tooltip[..63];
    }

    public void RebuildHiddenWindowsMenu()
    {
        if (_disposed)
        {
            return;
        }

        _hiddenWindowsItem.DropDownItems.Clear();
        var hiddenWindows = _getHiddenWindows();

        if (hiddenWindows.Count == 0)
        {
            var emptyItem = new ToolStripMenuItem("暂无已隐藏窗口") { Enabled = false };
            _hiddenWindowsItem.DropDownItems.Add(emptyItem);
            return;
        }

        foreach (var state in hiddenWindows)
        {
            var handle = state.Handle;
            var label = FormatHiddenWindowLabel(state);
            var item = new ToolStripMenuItem(label);
            item.Click += (_, _) => RestoreWindowRequested?.Invoke(this, handle);
            _hiddenWindowsItem.DropDownItems.Add(item);
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _trayIcon.Dispose();
    }

    internal static string FormatHiddenWindowLabel(WindowState state)
    {
        var title = state.Title.Length <= MaxTitleLength
            ? state.Title
            : $"{state.Title[..(MaxTitleLength - 3)]}...";
        return $"{state.ProcessName} - {title}（恢复）";
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var backgroundBrush = new SolidBrush(Color.FromArgb(0, 120, 212));
            using var roundedPath = CreateRoundedRectanglePath(new Rectangle(2, 2, 28, 28), 7);
            graphics.FillPath(backgroundBrush, roundedPath);

            using var windowPen = new Pen(Color.White, 2.2f);
            graphics.DrawRectangle(windowPen, 8, 9, 16, 12);
            graphics.DrawLine(windowPen, 8, 13, 24, 13);

            using var taskbarBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
            graphics.FillRectangle(taskbarBrush, 10, 24, 12, 2.5f);
        }

        return TaskbarGhost.Native.NativeIconHelper.CreateManagedIcon(bitmap);
    }

    private static GraphicsPath CreateRoundedRectanglePath(Rectangle bounds, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
