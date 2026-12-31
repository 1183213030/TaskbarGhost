using System.Drawing.Drawing2D;
using System.Reflection;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

public sealed class TrayContextMenu : IDisposable
{
    private const int MaxTitleLength = 40;
    private const string EmbeddedIconResourceName = "TaskbarGhost.Resources.TaskbarGhost.ico";

    private readonly Func<IReadOnlyList<WindowState>> _getHiddenWindows;
    private readonly Func<IReadOnlyList<WindowState>> _getTaskbarOnlyWindows;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _toggleVisibilityItem;
    private readonly ToolStripMenuItem _taskbarOnlyWindowsItem;
    private readonly ToolStripMenuItem _hiddenWindowsItem;
    private readonly ToolStripMenuItem _restoreAllItem;
    private readonly ToolStripMenuItem _toggleAutoRulesItem;
    private readonly Icon _trayIcon;
    private bool _autoRulesEnabled = true;
    private bool _mainWindowVisible = true;
    private bool _disposed;

    public TrayContextMenu(
        Func<IReadOnlyList<WindowState>> getHiddenWindows,
        Func<IReadOnlyList<WindowState>>? getTaskbarOnlyWindows = null)
    {
        _getHiddenWindows = getHiddenWindows ?? throw new ArgumentNullException(nameof(getHiddenWindows));
        _getTaskbarOnlyWindows = getTaskbarOnlyWindows ?? (static () => Array.Empty<WindowState>());
        _trayIcon = CreateAppIcon();

        _menu = new ContextMenuStrip();
        _menu.Opening += (_, _) => RebuildHiddenWindowsMenu();

        var quickOpenItem = new ToolStripMenuItem("快速切换 / 打开窗口 (Ctrl+Alt+R)");
        quickOpenItem.Click += (_, _) => QuickRestoreRequested?.Invoke(this, EventArgs.Empty);

        _toggleVisibilityItem = new ToolStripMenuItem("隐藏主界面到托盘");
        _toggleVisibilityItem.Click += (_, _) => ToggleMainWindowRequested?.Invoke(this, EventArgs.Empty);

        _taskbarOnlyWindowsItem = new ToolStripMenuItem("无任务栏窗口（点击置前）");

        _hiddenWindowsItem = new ToolStripMenuItem("已隐藏窗口");

        _restoreAllItem = new ToolStripMenuItem("恢复全部窗口");
        _restoreAllItem.Click += (_, _) => RestoreAllRequested?.Invoke(this, EventArgs.Empty);

        _toggleAutoRulesItem = new ToolStripMenuItem("暂停自动规则");
        _toggleAutoRulesItem.Click += (_, _) => ToggleAutoRulesRequested?.Invoke(this, EventArgs.Empty);

        var settingsItem = new ToolStripMenuItem("设置");
        settingsItem.Click += (_, _) => OpenSettingsRequested?.Invoke(this, EventArgs.Empty);

        var exitItem = new ToolStripMenuItem("安全退出（恢复全部窗口）");
        exitItem.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);

        _menu.Items.Add(quickOpenItem);
        _menu.Items.Add(_toggleVisibilityItem);
        _menu.Items.Add(_taskbarOnlyWindowsItem);
        _menu.Items.Add(_hiddenWindowsItem);
        _menu.Items.Add(_restoreAllItem);
        _menu.Items.Add(_toggleAutoRulesItem);
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _trayIcon,
            Text = "TaskbarGhost - 窗口与任务栏管理",
            ContextMenuStrip = _menu,
            Visible = false
        };
        _notifyIcon.DoubleClick += (_, _) => ToggleMainWindowRequested?.Invoke(this, EventArgs.Empty);

        RebuildHiddenWindowsMenu();
    }

    public event EventHandler? QuickRestoreRequested;
    public event EventHandler? ToggleMainWindowRequested;
    public event EventHandler<nint>? FocusTaskbarOnlyWindowRequested;
    public event EventHandler<nint>? RestoreWindowRequested;
    public event EventHandler? RestoreAllRequested;
    public event EventHandler? ToggleAutoRulesRequested;
    public event EventHandler? OpenSettingsRequested;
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

    internal ToolStripMenuItem TaskbarOnlyWindowsMenuItem => _taskbarOnlyWindowsItem;
    internal ToolStripMenuItem HiddenWindowsMenuItem => _hiddenWindowsItem;
    internal ToolStripMenuItem ToggleAutoRulesMenuItem => _toggleAutoRulesItem;
    internal ToolStripMenuItem ToggleVisibilityMenuItem => _toggleVisibilityItem;

    public void UpdateMainWindowVisibility(bool isVisible)
    {
        if (_disposed)
        {
            return;
        }

        _mainWindowVisible = isVisible;
        _toggleVisibilityItem.Text = _mainWindowVisible ? "隐藏主界面到托盘" : "打开主界面";
    }

    public void RefreshMenu(int hiddenWindowCount, int hiddenTaskbarCount, bool autoRulesEnabled = true)
    {
        if (_disposed)
        {
            return;
        }

        _autoRulesEnabled = autoRulesEnabled;
        _toggleAutoRulesItem.Text = _autoRulesEnabled ? "暂停自动规则" : "启用自动规则";
        _toggleVisibilityItem.Text = _mainWindowVisible ? "隐藏主界面到托盘" : "打开主界面";

        RebuildHiddenWindowsMenu();
        var tooltip = hiddenWindowCount == 0 && hiddenTaskbarCount == 0
            ? (_autoRulesEnabled ? "TaskbarGhost - 运行中" : "TaskbarGhost - 自动规则已暂停")
            : $"TaskbarGhost - 隐藏窗口 {hiddenWindowCount} | 隐藏任务栏 {hiddenTaskbarCount}";

        _notifyIcon.Text = tooltip.Length <= 63 ? tooltip : tooltip[..63];
    }

    public void RebuildHiddenWindowsMenu()
    {
        if (_disposed)
        {
            return;
        }

        _taskbarOnlyWindowsItem.DropDownItems.Clear();
        var taskbarOnlyWindows = _getTaskbarOnlyWindows();
        if (taskbarOnlyWindows.Count == 0)
        {
            _taskbarOnlyWindowsItem.DropDownItems.Add(new ToolStripMenuItem("暂无无任务栏窗口") { Enabled = false });
        }
        else
        {
            foreach (var state in taskbarOnlyWindows)
            {
                var handle = state.Handle;
                var label = FormatTaskbarOnlyWindowLabel(state);
                var item = new ToolStripMenuItem(label);
                item.Click += (_, _) => FocusTaskbarOnlyWindowRequested?.Invoke(this, handle);
                _taskbarOnlyWindowsItem.DropDownItems.Add(item);
            }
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

    internal static string FormatTaskbarOnlyWindowLabel(WindowState state)
    {
        var title = state.Title.Length <= MaxTitleLength
            ? state.Title
            : $"{state.Title[..(MaxTitleLength - 3)]}...";
        return $"{state.ProcessName} - {title}（置前）";
    }

    internal static Icon CreateAppIcon()
    {
        var assembly = Assembly.GetExecutingAssembly();
        using var stream = assembly.GetManifestResourceStream(EmbeddedIconResourceName);
        if (stream is not null)
        {
            return new Icon(stream);
        }

        return CreateFallbackIcon();
    }

    private static Icon CreateFallbackIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            using var backgroundBrush = new SolidBrush(UiTheme.AccentBlue);
            using var roundedPath = VectorIconPainter.CreateRoundedPath(new RectangleF(2, 2, 28, 28), 7);
            graphics.FillPath(backgroundBrush, roundedPath);

            using var windowPen = new Pen(Color.White, 2.2f);
            graphics.DrawRectangle(windowPen, 8, 9, 16, 12);
            graphics.DrawLine(windowPen, 8, 13, 24, 13);

            using var taskbarBrush = new SolidBrush(Color.FromArgb(200, 255, 255, 255));
            graphics.FillRectangle(taskbarBrush, 10, 24, 12, 2.5f);
        }

        return TaskbarGhost.Native.NativeIconHelper.CreateManagedIcon(bitmap);
    }
}
