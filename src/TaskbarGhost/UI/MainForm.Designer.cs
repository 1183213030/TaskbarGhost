#nullable enable

using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

partial class MainForm
{
    private readonly System.ComponentModel.IContainer? components = null;

    // Layout shell
    private Panel _sidebarPanel = null!;
    private Panel _contentHostPanel = null!;
    private Panel _headerPanel = null!;
    private Panel _pageContainerPanel = null!;
    private Panel _footerPanel = null!;

    // Sidebar navigation
    private SidebarNavButton _navWindowsButton = null!;
    private SidebarNavButton _navRulesButton = null!;
    private SidebarNavButton _navHiddenButton = null!;
    private SidebarNavButton _navSettingsButton = null!;

    // Header
    private Label _pageTitleLabel = null!;
    private Label _autoRulesStatusBadge = null!;
    private FluentPillButton _headerToggleSelfTaskbarButton = null!;
    private FluentPillButton _headerHideToTrayButton = null!;
    private FluentPillButton _headerRestoreAllButton = null!;
    private FluentPillButton _sidebarExitButton = null!;

    // Pages
    private Panel _windowsPage = null!;
    private Panel _rulesPage = null!;
    private Panel _hiddenPage = null!;
    private Panel _settingsPage = null!;

    // Overview cards (Windows page)
    private Label _statTotalValueLabel = null!;
    private Label _statTaskbarValueLabel = null!;
    private Label _statHiddenValueLabel = null!;
    private Label _statRulesSubLabel = null!;
    private FluentToggleSwitch _autoRulesToggle = null!;

    // Filter bar (Windows page)
    private FluentPillButton _filterAllButton = null!;
    private FluentPillButton _filterTaskbarButton = null!;
    private FluentPillButton _filterHiddenButton = null!;
    private ComboBox _searchScopeCombo = null!;
    private TextBox _searchBox = null!;
    private FluentPillButton _refreshButton = null!;

    // Window actions & grid (Windows page)
    private FluentPillButton _hideTaskbarButton = null!;
    private FluentPillButton _hideWindowButton = null!;
    private FluentPillButton _restoreSelectedButton = null!;
    private FluentPillButton _batchHideTaskbarButton = null!;
    private FluentPillButton _batchHideWindowButton = null!;
    private FluentPillButton _batchRestoreButton = null!;
    private FluentPillButton _createRuleFromWindowButton = null!;
    private DoubleBufferedDataGridView _windowGrid = null!;
    private ContextMenuStrip _windowContextMenu = null!;
    private Panel _browserDetailPanel = null!;
    private Label _browserDetailHeaderLabel = null!;
    private Label _browserDetailTabsLabel = null!;
    private FluentPillButton _focusWindowButton = null!;

    // Rules page
    private FluentPillButton _addRuleButton = null!;
    private FluentPillButton _editRuleButton = null!;
    private FluentPillButton _toggleRuleEnabledButton = null!;
    private FluentPillButton _applyRuleNowButton = null!;
    private FluentPillButton _deleteRuleButton = null!;
    private DoubleBufferedDataGridView _rulesGrid = null!;

    // Hidden recovery page
    private FluentPillButton _hiddenPageFocusButton = null!;
    private FluentPillButton _hiddenPageRestoreButton = null!;
    private FluentPillButton _hiddenPageRestoreAllButton = null!;
    private DoubleBufferedDataGridView _hiddenGrid = null!;

    // Settings page
    private FluentToggleSwitch _settingsAutoRulesToggle = null!;
    private FluentToggleSwitch _startupToggle = null!;
    private FluentToggleSwitch _closeToTrayToggle = null!;
    private FluentToggleSwitch _minimizeToTrayToggle = null!;
    private FluentToggleSwitch _hideSelfTaskbarToggle = null!;
    private ComboBox _hotKeyHideModeCombo = null!;
    private NumericUpDown _scanIntervalInput = null!;
    private TextBox _hotKeyHideActiveBox = null!;
    private TextBox _hotKeyOpenRestoreBox = null!;
    private TextBox _hotKeyRestoreAllBox = null!;
    private TextBox _hotKeyToggleMainBox = null!;
    private Label _hotKeyStatusLabel = null!;
    private Label _shortcutStatusLabel = null!;
    private FluentPillButton _desktopShortcutButton = null!;
    private FluentPillButton _startMenuShortcutButton = null!;
    private Label _configPathValueLabel = null!;
    private FluentPillButton _saveSettingsButton = null!;
    private FluentPillButton _saveHotKeysButton = null!;
    private FluentPillButton _openConfigFolderButton = null!;
    private FluentPillButton _openLogsFolderButton = null!;
    private FluentPillButton _resetConfigButton = null!;
    private FluentPillButton _openWindowsTaskbarSettingsButton = null!;

    // Footer
    private Label _statusLabel = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CleanupSystemHooks();
            _quickRestoreForm.Dispose();
            _scanTimer.Dispose();
            _hotKeyManager.Dispose();
            _trayContextMenu.Dispose();
            _windowManager.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        SuspendLayout();

        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = UiTheme.CanvasBackground;
        ClientSize = new Size(1180, 740);
        MinimumSize = new Size(800, 520);
        Font = UiTheme.CreateFont(9F);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "TaskbarGhost";

        BuildSidebar();
        BuildContentShell();
        BuildWindowsPage();
        BuildRulesPage();
        BuildHiddenPage();
        BuildSettingsPage();

        Controls.Add(_contentHostPanel);
        Controls.Add(_sidebarPanel);

        ResumeLayout(false);
    }

    private void BuildSidebar()
    {
        _sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 192,
            BackColor = UiTheme.SidebarBackground,
            Padding = new Padding(14, 18, 14, 16)
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = Color.Transparent
        };
        brandPanel.Paint += (_, e) =>
        {
            VectorIconPainter.DrawIcon(e.Graphics, VectorIconKind.ShieldCheck, new RectangleF(8, 8, 22, 22), UiTheme.AccentBlue, 1.8f);
        };

        var brandTitle = new Label
        {
            Text = "TaskbarGhost",
            Font = UiTheme.CreateFont(11.5F, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            Location = new Point(36, 5),
            AutoSize = true
        };

        var brandSubtitle = new Label
        {
            Text = "窗口与任务栏管理",
            Font = UiTheme.CreateFont(8F),
            ForeColor = UiTheme.TextSecondary,
            Location = new Point(36, 28),
            AutoSize = true
        };

        brandPanel.Controls.Add(brandTitle);
        brandPanel.Controls.Add(brandSubtitle);

        var navPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 0)
        };

        _navWindowsButton = CreateNavButton("窗口管理", VectorIconKind.AppWindow, true);
        _navRulesButton = CreateNavButton("自动规则", VectorIconKind.Sliders, false);
        _navHiddenButton = CreateNavButton("无任务栏 / 隐藏", VectorIconKind.EyeOff, false);
        _navSettingsButton = CreateNavButton("设置", VectorIconKind.Settings, false);

        _navWindowsButton.Click += (_, _) => SwitchPage(NavPage.Windows);
        _navRulesButton.Click += (_, _) => SwitchPage(NavPage.Rules);
        _navHiddenButton.Click += (_, _) => SwitchPage(NavPage.Hidden);
        _navSettingsButton.Click += (_, _) => SwitchPage(NavPage.Settings);

        navPanel.Controls.Add(_navWindowsButton);
        navPanel.Controls.Add(_navRulesButton);
        navPanel.Controls.Add(_navHiddenButton);
        navPanel.Controls.Add(_navSettingsButton);

        var sidebarFooterPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 76,
            BackColor = Color.Transparent
        };

        _sidebarExitButton = new FluentPillButton
        {
            Text = "安全退出程序",
            Variant = PillButtonVariant.Secondary,
            Size = new Size(164, 34),
            CornerRadius = 10,
            Location = new Point(0, 4)
        };
        _sidebarExitButton.Click += (_, _) => ExitApplication();

        var footerBadge = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            Text = "v1.4.0 · x64 普通权限",
            Font = UiTheme.CreateFont(8F),
            ForeColor = UiTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        };

        sidebarFooterPanel.Controls.Add(_sidebarExitButton);
        sidebarFooterPanel.Controls.Add(footerBadge);

        _sidebarPanel.Controls.Add(navPanel);
        _sidebarPanel.Controls.Add(brandPanel);
        _sidebarPanel.Controls.Add(sidebarFooterPanel);
    }

    private static SidebarNavButton CreateNavButton(string text, VectorIconKind icon, bool active) => new()
    {
        Text = text,
        IconKind = icon,
        IsActive = active,
        Size = new Size(164, 40),
        Margin = new Padding(0, 0, 0, 6)
    };

    private void BuildContentShell()
    {
        _contentHostPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiTheme.CanvasBackground,
            Padding = new Padding(22, 16, 22, 12)
        };

        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.Transparent
        };

        _pageTitleLabel = new Label
        {
            Text = "窗口管理",
            Font = UiTheme.CreateFont(15.5F, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 6)
        };

        var headerRightFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 5, 0, 0)
        };

        _headerToggleSelfTaskbarButton = new FluentPillButton
        {
            Text = "隐藏自身任务栏",
            IconKind = VectorIconKind.AppWindow,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(138, 34),
            Margin = new Padding(8, 0, 0, 0)
        };
        _headerToggleSelfTaskbarButton.Click += HeaderToggleSelfTaskbarButton_Click;

        _headerHideToTrayButton = new FluentPillButton
        {
            Text = "隐藏到托盘",
            IconKind = VectorIconKind.EyeOff,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(116, 34),
            Margin = new Padding(8, 0, 0, 0)
        };
        _headerHideToTrayButton.Click += (_, _) => HideToTray();

        _headerRestoreAllButton = new FluentPillButton
        {
            Text = "恢复全部",
            IconKind = VectorIconKind.RotateCcw,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(106, 34),
            Margin = new Padding(8, 0, 0, 0)
        };
        _headerRestoreAllButton.Click += RestoreAllButton_Click;

        _autoRulesStatusBadge = new Label
        {
            Text = "自动规则运行中",
            Font = UiTheme.CreateFont(8.5F, FontStyle.Bold),
            ForeColor = Color.FromArgb(21, 128, 61),
            BackColor = UiTheme.SuccessSoftGreen,
            AutoSize = false,
            Size = new Size(116, 28),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 3, 0, 0)
        };

        headerRightFlow.Controls.Add(_headerHideToTrayButton);
        headerRightFlow.Controls.Add(_headerToggleSelfTaskbarButton);
        headerRightFlow.Controls.Add(_headerRestoreAllButton);
        headerRightFlow.Controls.Add(_autoRulesStatusBadge);

        _headerPanel.Controls.Add(_pageTitleLabel);
        _headerPanel.Controls.Add(headerRightFlow);

        _pageContainerPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 8, 0, 8)
        };

        _footerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 24,
            BackColor = Color.Transparent
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "正在初始化窗口列表...",
            Font = UiTheme.CreateFont(8.5F),
            ForeColor = UiTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _footerPanel.Controls.Add(_statusLabel);

        _contentHostPanel.Controls.Add(_pageContainerPanel);
        _contentHostPanel.Controls.Add(_headerPanel);
        _contentHostPanel.Controls.Add(_footerPanel);
    }

    private void BuildWindowsPage()
    {
        _windowsPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

        // 1. Overview 4-card grid
        var overviewTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 96,
            ColumnCount = 4,
            RowCount = 1,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };
        for (var i = 0; i < 4; i++)
        {
            overviewTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
        }
        overviewTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        overviewTable.Controls.Add(CreateStatCard("当前窗口", "0", "实时扫描桌面窗口", UiTheme.TextPrimary, out _statTotalValueLabel, new Padding(0, 0, 10, 0)), 0, 0);
        overviewTable.Controls.Add(CreateStatCard("仅隐藏任务栏", "0", "窗口可见 · 保留 Alt+Tab", UiTheme.AccentBlue, out _statTaskbarValueLabel, new Padding(0, 0, 10, 0)), 1, 0);
        overviewTable.Controls.Add(CreateStatCard("已隐藏窗口", "0", "进程保活 · 托盘可恢复", UiTheme.WarningAmber, out _statHiddenValueLabel, new Padding(0, 0, 10, 0)), 2, 0);
        overviewTable.Controls.Add(CreateAutoRulesStatCard(), 3, 0);

        // 2. Capsule Filter & Search Bar Card
        var filterHost = new Panel
        {
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = Color.Transparent
        };
        var filterCard = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 9, 12, 9)
        };

        var leftFilterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 340,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        _filterAllButton = new FluentPillButton { Text = "全部窗口", Variant = PillButtonVariant.Primary, Size = new Size(92, 32), Margin = new Padding(0, 1, 6, 0) };
        _filterTaskbarButton = new FluentPillButton { Text = "仅隐藏任务栏", Variant = PillButtonVariant.Ghost, Size = new Size(112, 32), Margin = new Padding(0, 1, 6, 0) };
        _filterHiddenButton = new FluentPillButton { Text = "已隐藏窗口", Variant = PillButtonVariant.Ghost, Size = new Size(102, 32), Margin = new Padding(0, 1, 0, 0) };

        _filterAllButton.Click += (_, _) => SetWindowFilter(WindowListFilter.All);
        _filterTaskbarButton.Click += (_, _) => SetWindowFilter(WindowListFilter.TaskbarOnly);
        _filterHiddenButton.Click += (_, _) => SetWindowFilter(WindowListFilter.HiddenOnly);

        leftFilterFlow.Controls.Add(_filterAllButton);
        leftFilterFlow.Controls.Add(_filterTaskbarButton);
        leftFilterFlow.Controls.Add(_filterHiddenButton);

        var rightSearchFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 430,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Margin = new Padding(0)
        };

        _refreshButton = new FluentPillButton
        {
            Text = "刷新",
            IconKind = VectorIconKind.Refresh,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(84, 32),
            Margin = new Padding(6, 1, 0, 0)
        };
        _refreshButton.Click += RefreshButton_Click;

        _searchBox = new TextBox
        {
            Width = 210,
            PlaceholderText = "搜索进程、标题、标签页或 URL...",
            BorderStyle = BorderStyle.FixedSingle,
            Font = UiTheme.CreateFont(9F),
            Margin = new Padding(6, 5, 0, 0)
        };
        _searchBox.TextChanged += (_, _) => ApplyWindowFilterToGrid();

        _searchScopeCombo = new ComboBox
        {
            Width = 118,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = UiTheme.CreateFont(9F),
            Margin = new Padding(0, 5, 0, 0)
        };
        _searchScopeCombo.Items.AddRange(new object[] { "全部字段", "按进程名", "按窗口标题", "按标签/配置/URL" });
        _searchScopeCombo.SelectedIndex = 0;
        _searchScopeCombo.SelectedIndexChanged += (_, _) => ApplyWindowFilterToGrid();

        rightSearchFlow.Controls.Add(_refreshButton);
        rightSearchFlow.Controls.Add(_searchBox);
        rightSearchFlow.Controls.Add(_searchScopeCombo);

        filterCard.Controls.Add(rightSearchFlow);
        filterCard.Controls.Add(leftFilterFlow);
        filterHost.Controls.Add(filterCard);

        // 3. Main Window Table Card
        var tableHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = Color.Transparent
        };
        var tableCard = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 12)
        };

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 0, 0, 8)
        };

        _hideTaskbarButton = new FluentPillButton { Text = "仅隐藏任务栏", Variant = PillButtonVariant.Primary, Size = new Size(112, 32), CornerRadius = 10, Margin = new Padding(0, 0, 6, 0) };
        _hideWindowButton = new FluentPillButton { Text = "隐藏窗口", Variant = PillButtonVariant.Secondary, Size = new Size(92, 32), CornerRadius = 10, Margin = new Padding(0, 0, 6, 0) };
        _restoreSelectedButton = new FluentPillButton { Text = "恢复选中", Variant = PillButtonVariant.Secondary, Size = new Size(92, 32), CornerRadius = 10, Margin = new Padding(0, 0, 14, 0) };
        _batchHideTaskbarButton = new FluentPillButton { Text = "同进程隐藏任务栏", Variant = PillButtonVariant.Secondary, Size = new Size(134, 32), CornerRadius = 10, Margin = new Padding(0, 0, 6, 0) };
        _batchHideWindowButton = new FluentPillButton { Text = "同进程隐藏窗口", Variant = PillButtonVariant.Secondary, Size = new Size(122, 32), CornerRadius = 10, Margin = new Padding(0, 0, 6, 0) };
        _batchRestoreButton = new FluentPillButton { Text = "同进程恢复", Variant = PillButtonVariant.Secondary, Size = new Size(100, 32), CornerRadius = 10, Margin = new Padding(0, 0, 14, 0) };
        _createRuleFromWindowButton = new FluentPillButton { Text = "设为规则", IconKind = VectorIconKind.Plus, Variant = PillButtonVariant.Secondary, Size = new Size(100, 32), CornerRadius = 10, Margin = new Padding(0) };

        _hideTaskbarButton.Click += HideTaskbarButton_Click;
        _hideWindowButton.Click += HideWindowButton_Click;
        _restoreSelectedButton.Click += RestoreSelectedButton_Click;
        _batchHideTaskbarButton.Click += BatchHideTaskbarButton_Click;
        _batchHideWindowButton.Click += BatchHideWindowButton_Click;
        _batchRestoreButton.Click += BatchRestoreButton_Click;
        _createRuleFromWindowButton.Click += CreateRuleFromSelectedWindow_Click;

        actionFlow.Controls.AddRange(new Control[]
        {
            _hideTaskbarButton, _hideWindowButton, _restoreSelectedButton,
            _batchHideTaskbarButton, _batchHideWindowButton, _batchRestoreButton,
            _createRuleFromWindowButton
        });

        _windowGrid = new DoubleBufferedDataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.Title), HeaderText = "窗口标题", FillWeight = 22 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.ProcessName), HeaderText = "进程", FillWeight = 10 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColBrowserDetails", DataPropertyName = nameof(WindowListItem.BrowserSummaryText), HeaderText = "配置 / 独立标签页", FillWeight = 26 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColWindowStatus", DataPropertyName = nameof(WindowListItem.WindowStatusText), HeaderText = "窗口状态", FillWeight = 8 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "ColTaskbarStatus", DataPropertyName = nameof(WindowListItem.TaskbarStatusText), HeaderText = "任务栏状态", FillWeight = 11 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.ExecutablePath), HeaderText = "可执行文件路径", FillWeight = 16 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.HandleHex), HeaderText = "HWND", FillWeight = 8 });
        _windowGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.ProcessId), HeaderText = "PID", FillWeight = 7 });

        BuildWindowContextMenu();
        _windowGrid.ContextMenuStrip = _windowContextMenu;
        _windowGrid.CellMouseDown += WindowGrid_CellMouseDown;
        _windowGrid.CellFormatting += WindowGrid_CellFormatting;
        _windowGrid.CellDoubleClick += WindowGrid_CellDoubleClick;

        _browserDetailPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 66,
            BackColor = UiTheme.SubtleSurface,
            Padding = new Padding(12, 8, 12, 8)
        };
        _browserDetailPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(UiTheme.CardBorder, 1f);
            e.Graphics.DrawLine(pen, 0, 0, _browserDetailPanel.Width, 0);
        };

        _focusWindowButton = new FluentPillButton
        {
            Text = "定位窗口",
            IconKind = VectorIconKind.ExternalLink,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(102, 32),
            CornerRadius = 10,
            Dock = DockStyle.Right,
            Margin = new Padding(8, 8, 0, 8)
        };
        _focusWindowButton.Click += FocusSelectedWindow_Click;

        var detailTextHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 0, 10, 0)
        };

        _browserDetailHeaderLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 22,
            Font = UiTheme.CreateFont(8.5F, FontStyle.Bold),
            ForeColor = UiTheme.TextPrimary,
            AutoEllipsis = true,
            Text = "选中任意窗口以查看详细信息；浏览器窗口将自动展示用户配置分组、当前地址与独立标签页列表。"
        };

        _browserDetailTabsLabel = new Label
        {
            Dock = DockStyle.Fill,
            Font = UiTheme.CreateFont(8.3F),
            ForeColor = UiTheme.TextSecondary,
            AutoEllipsis = true,
            Text = string.Empty
        };

        detailTextHost.Controls.Add(_browserDetailTabsLabel);
        detailTextHost.Controls.Add(_browserDetailHeaderLabel);
        _browserDetailPanel.Controls.Add(detailTextHost);
        _browserDetailPanel.Controls.Add(_focusWindowButton);

        tableCard.Controls.Add(_windowGrid);
        tableCard.Controls.Add(_browserDetailPanel);
        tableCard.Controls.Add(actionFlow);
        tableHost.Controls.Add(tableCard);

        _windowsPage.Controls.Add(tableHost);
        _windowsPage.Controls.Add(filterHost);
        _windowsPage.Controls.Add(overviewTable);

        _pageContainerPanel.Controls.Add(_windowsPage);
    }

    private void BuildWindowContextMenu()
    {
        _windowContextMenu = new ContextMenuStrip();

        var focusItem = new ToolStripMenuItem("定位并置前此窗口");
        focusItem.Click += FocusSelectedWindow_Click;

        var hideTaskbarItem = new ToolStripMenuItem("仅隐藏任务栏按钮（保留窗口与 Alt+Tab）");
        hideTaskbarItem.Click += HideTaskbarButton_Click;

        var hideWindowItem = new ToolStripMenuItem("隐藏窗口到后台（进程保持运行）");
        hideWindowItem.Click += HideWindowButton_Click;

        var restoreItem = new ToolStripMenuItem("恢复此窗口正常显示");
        restoreItem.Click += RestoreSelectedButton_Click;

        var profileTaskbarItem = new ToolStripMenuItem("同浏览器配置分组全部：仅隐藏任务栏按钮");
        profileTaskbarItem.Click += BatchProfileHideTaskbar_Click;

        var profileHideItem = new ToolStripMenuItem("同浏览器配置分组全部：隐藏窗口到后台");
        profileHideItem.Click += BatchProfileHideWindow_Click;

        var profileRestoreItem = new ToolStripMenuItem("同浏览器配置分组全部：恢复正常显示");
        profileRestoreItem.Click += BatchProfileRestore_Click;

        var batchTaskbarItem = new ToolStripMenuItem("同进程全部：仅隐藏任务栏按钮");
        batchTaskbarItem.Click += BatchHideTaskbarButton_Click;

        var batchHideItem = new ToolStripMenuItem("同进程全部：隐藏窗口到后台");
        batchHideItem.Click += BatchHideWindowButton_Click;

        var batchRestoreItem = new ToolStripMenuItem("同进程全部：恢复正常显示");
        batchRestoreItem.Click += BatchRestoreButton_Click;

        var ruleItem = new ToolStripMenuItem("为此软件 / 配置创建或编辑自动规则...");
        ruleItem.Click += CreateRuleFromSelectedWindow_Click;

        _windowContextMenu.Items.AddRange(new ToolStripItem[]
        {
            focusItem,
            new ToolStripSeparator(),
            hideTaskbarItem,
            hideWindowItem,
            restoreItem,
            new ToolStripSeparator(),
            profileTaskbarItem,
            profileHideItem,
            profileRestoreItem,
            new ToolStripSeparator(),
            batchTaskbarItem,
            batchHideItem,
            batchRestoreItem,
            new ToolStripSeparator(),
            ruleItem
        });
    }

    private RoundedCardPanel CreateStatCard(
        string title,
        string initialValue,
        string subtitle,
        Color valueColor,
        out Label valueLabel,
        Padding margin)
    {
        var card = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = margin,
            Padding = new Padding(16, 12, 16, 12)
        };

        var titleLabel = new Label
        {
            Text = title,
            Font = UiTheme.CreateFont(8.5F),
            ForeColor = UiTheme.TextSecondary,
            Location = new Point(16, 12),
            AutoSize = true
        };

        valueLabel = new Label
        {
            Text = initialValue,
            Font = UiTheme.CreateFont(20F, FontStyle.Bold),
            ForeColor = valueColor,
            Location = new Point(14, 32),
            AutoSize = true
        };

        var subLabel = new Label
        {
            Text = subtitle,
            Font = UiTheme.CreateFont(8F),
            ForeColor = UiTheme.TextMuted,
            Location = new Point(16, 68),
            AutoSize = true
        };

        card.Controls.Add(titleLabel);
        card.Controls.Add(valueLabel);
        card.Controls.Add(subLabel);
        return card;
    }

    private RoundedCardPanel CreateAutoRulesStatCard()
    {
        var card = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            Padding = new Padding(16, 12, 16, 12)
        };

        var titleLabel = new Label
        {
            Text = "自动规则引擎",
            Font = UiTheme.CreateFont(8.5F),
            ForeColor = UiTheme.TextSecondary,
            Location = new Point(16, 12),
            AutoSize = true
        };

        _autoRulesToggle = new FluentToggleSwitch
        {
            Checked = true,
            Location = new Point(16, 39),
            Size = new Size(46, 24)
        };
        _autoRulesToggle.CheckedChanged += AutoRulesToggle_CheckedChanged;

        _statRulesSubLabel = new Label
        {
            Text = "已启用 0 条规则 · 1s 扫描",
            Font = UiTheme.CreateFont(8F),
            ForeColor = UiTheme.TextMuted,
            Location = new Point(16, 68),
            AutoSize = true
        };

        card.Controls.Add(titleLabel);
        card.Controls.Add(_autoRulesToggle);
        card.Controls.Add(_statRulesSubLabel);
        return card;
    }

    private void BuildRulesPage()
    {
        _rulesPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

        var infoCard = new RoundedCardPanel
        {
            Dock = DockStyle.Top,
            Height = 56,
            Padding = new Padding(16, 10, 16, 10)
        };
        var infoLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "规则按完整可执行文件路径保存与校验：自动应用仅对提供完整路径且已启用的规则生效，避免误操作同名程序。",
            Font = UiTheme.CreateFont(8.8F),
            ForeColor = UiTheme.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        infoCard.Controls.Add(infoLabel);

        var rulesHost = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 10, 0, 0),
            BackColor = Color.Transparent
        };
        var rulesCard = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 12)
        };

        var rulesActionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _addRuleButton = new FluentPillButton { Text = "新建规则", IconKind = VectorIconKind.Plus, Variant = PillButtonVariant.Primary, Size = new Size(104, 32), CornerRadius = 10, Margin = new Padding(0, 0, 8, 0) };
        _editRuleButton = new FluentPillButton { Text = "编辑规则", IconKind = VectorIconKind.Edit, Variant = PillButtonVariant.Secondary, Size = new Size(104, 32), CornerRadius = 10, Margin = new Padding(0, 0, 8, 0) };
        _toggleRuleEnabledButton = new FluentPillButton { Text = "启用 / 禁用", Variant = PillButtonVariant.Secondary, Size = new Size(104, 32), CornerRadius = 10, Margin = new Padding(0, 0, 8, 0) };
        _applyRuleNowButton = new FluentPillButton { Text = "手动应用", IconKind = VectorIconKind.Play, Variant = PillButtonVariant.Secondary, Size = new Size(104, 32), CornerRadius = 10, Margin = new Padding(0, 0, 8, 0) };
        _deleteRuleButton = new FluentPillButton { Text = "删除规则", IconKind = VectorIconKind.Trash, Variant = PillButtonVariant.Danger, Size = new Size(104, 32), CornerRadius = 10, Margin = new Padding(0) };

        _addRuleButton.Click += AddRuleButton_Click;
        _editRuleButton.Click += EditRuleButton_Click;
        _toggleRuleEnabledButton.Click += ToggleRuleEnabledButton_Click;
        _applyRuleNowButton.Click += ApplyRuleNowButton_Click;
        _deleteRuleButton.Click += DeleteRuleButton_Click;

        rulesActionFlow.Controls.AddRange(new Control[]
        {
            _addRuleButton, _editRuleButton, _toggleRuleEnabledButton, _applyRuleNowButton, _deleteRuleButton
        });

        _rulesGrid = new DoubleBufferedDataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.ProcessName), HeaderText = "软件 / 进程名", FillWeight = 14 });
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.ModeDisplayText), HeaderText = "管理模式", FillWeight = 12 });
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.ScopeFilterDisplayText), HeaderText = "配置 / 标签匹配范围", FillWeight = 22 });
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.StatusDisplayText), HeaderText = "状态", FillWeight = 9 });
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.AutoApplyDisplayText), HeaderText = "触发方式", FillWeight = 11 });
        _rulesGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowRule.ExecutablePath), HeaderText = "完整可执行文件路径", FillWeight = 32 });
        _rulesGrid.SelectionChanged += (_, _) => UpdateRuleActionButtonStates();
        _rulesGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditRuleButton_Click(this, EventArgs.Empty); };

        rulesCard.Controls.Add(_rulesGrid);
        rulesCard.Controls.Add(rulesActionFlow);
        rulesHost.Controls.Add(rulesCard);

        _rulesPage.Controls.Add(rulesHost);
        _rulesPage.Controls.Add(infoCard);

        _pageContainerPanel.Controls.Add(_rulesPage);
    }

    private void BuildHiddenPage()
    {
        _hiddenPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false };

        var card = new RoundedCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 12)
        };

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _hiddenPageFocusButton = new FluentPillButton
        {
            Text = "置前打开（保持无任务栏）",
            IconKind = VectorIconKind.ExternalLink,
            Variant = PillButtonVariant.Primary,
            Size = new Size(188, 32),
            CornerRadius = 10,
            Margin = new Padding(0, 0, 8, 0)
        };
        _hiddenPageFocusButton.Click += HiddenPageFocusButton_Click;

        _hiddenPageRestoreButton = new FluentPillButton
        {
            Text = "恢复任务栏图标",
            IconKind = VectorIconKind.RotateCcw,
            Variant = PillButtonVariant.Secondary,
            Size = new Size(136, 32),
            CornerRadius = 10,
            Margin = new Padding(0, 0, 8, 0)
        };
        _hiddenPageRestoreButton.Click += HiddenPageRestoreButton_Click;

        _hiddenPageRestoreAllButton = new FluentPillButton
        {
            Text = "恢复全部受控窗口",
            Variant = PillButtonVariant.Secondary,
            Size = new Size(140, 32),
            CornerRadius = 10,
            Margin = new Padding(0)
        };
        _hiddenPageRestoreAllButton.Click += RestoreAllButton_Click;

        actionFlow.Controls.Add(_hiddenPageFocusButton);
        actionFlow.Controls.Add(_hiddenPageRestoreButton);
        actionFlow.Controls.Add(_hiddenPageRestoreAllButton);

        _hiddenGrid = new DoubleBufferedDataGridView
        {
            Dock = DockStyle.Fill,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.Title), HeaderText = "窗口标题", FillWeight = 26 });
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.ProcessName), HeaderText = "进程", FillWeight = 14 });
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.WindowStatusText), HeaderText = "窗口状态", FillWeight = 10 });
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.TaskbarStatusText), HeaderText = "任务栏状态", FillWeight = 14 });
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.ExecutablePath), HeaderText = "可执行文件路径", FillWeight = 26 });
        _hiddenGrid.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(WindowListItem.HandleHex), HeaderText = "HWND", FillWeight = 10 });
        _hiddenGrid.SelectionChanged += (_, _) => UpdateHiddenPageButtonStates();
        _hiddenGrid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) HiddenPageFocusButton_Click(this, EventArgs.Empty); };

        card.Controls.Add(_hiddenGrid);
        card.Controls.Add(actionFlow);
        _hiddenPage.Controls.Add(card);

        _pageContainerPanel.Controls.Add(_hiddenPage);
    }

    private void BuildSettingsPage()
    {
        _settingsPage = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Visible = false, AutoScroll = true };

        var stack = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.Transparent
        };

        // Card 1: Rule Engine, Scan Interval & Startup
        var scanCard = new RoundedCardPanel { Size = new Size(760, 192), Margin = new Padding(0, 0, 0, 12) };
        var scanTitle = new Label { Text = "自动扫描、规则调度与开机启动", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };
        var autoLabel = new Label { Text = "启用自动规则总开关（发现新窗口时自动按路径规则处理）", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 52), AutoSize = true };
        _settingsAutoRulesToggle = new FluentToggleSwitch { Location = new Point(440, 48), Size = new Size(46, 24), Checked = true };
        _settingsAutoRulesToggle.CheckedChanged += SettingsAutoRulesToggle_CheckedChanged;

        var startupLabel = new Label { Text = "开机自动启动（仅写入当前用户 HKCU Run，不申请管理员权限）", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 92), AutoSize = true };
        _startupToggle = new FluentToggleSwitch { Location = new Point(440, 88), Size = new Size(46, 24), Checked = false };
        _startupToggle.CheckedChanged += StartupToggle_CheckedChanged;

        var intervalLabel = new Label { Text = "新窗口定时扫描间隔（毫秒，建议 1000 ms）", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 136), AutoSize = true };
        _scanIntervalInput = new NumericUpDown
        {
            Minimum = AppSettings.MinScanIntervalMs,
            Maximum = AppSettings.MaxScanIntervalMs,
            Increment = 250,
            Value = AppSettings.DefaultScanIntervalMs,
            Location = new Point(320, 133),
            Width = 100
        };
        _saveSettingsButton = new FluentPillButton
        {
            Text = "保存设置",
            Variant = PillButtonVariant.Primary,
            Location = new Point(440, 129),
            Size = new Size(100, 32),
            CornerRadius = 10
        };
        _saveSettingsButton.Click += SaveSettingsButton_Click;

        scanCard.Controls.AddRange(new Control[]
        {
            scanTitle, autoLabel, _settingsAutoRulesToggle,
            startupLabel, _startupToggle,
            intervalLabel, _scanIntervalInput, _saveSettingsButton
        });

        // Card 1B: Self Visibility & Tray Behavior
        var selfHideCard = new RoundedCardPanel { Size = new Size(760, 176), Margin = new Padding(0, 0, 0, 12) };
        var selfHideTitle = new Label { Text = "TaskbarGhost 自身隐藏与托盘行为", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };

        var closeToTrayLabel = new Label { Text = "点击关闭按钮时隐藏到系统托盘（通过托盘“安全退出”或左下角按钮彻底退出）", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 52), AutoSize = true };
        _closeToTrayToggle = new FluentToggleSwitch { Location = new Point(540, 48), Size = new Size(46, 24), Checked = true };
        _closeToTrayToggle.CheckedChanged += SelfTraySettingToggle_CheckedChanged;

        var minimizeToTrayLabel = new Label { Text = "最小化主窗口时隐藏到系统托盘（双击托盘图标随时唤回）", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 92), AutoSize = true };
        _minimizeToTrayToggle = new FluentToggleSwitch { Location = new Point(540, 88), Size = new Size(46, 24), Checked = true };
        _minimizeToTrayToggle.CheckedChanged += SelfTraySettingToggle_CheckedChanged;

        var hideSelfTaskbarLabel = new Label { Text = "主界面打开时也隐藏 TaskbarGhost 自身的任务栏图标", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 132), AutoSize = true };
        _hideSelfTaskbarToggle = new FluentToggleSwitch { Location = new Point(540, 128), Size = new Size(46, 24), Checked = false };
        _hideSelfTaskbarToggle.CheckedChanged += SelfTraySettingToggle_CheckedChanged;

        selfHideCard.Controls.AddRange(new Control[]
        {
            selfHideTitle,
            closeToTrayLabel, _closeToTrayToggle,
            minimizeToTrayLabel, _minimizeToTrayToggle,
            hideSelfTaskbarLabel, _hideSelfTaskbarToggle
        });

        // Card 2: Global Hotkeys
        var hotKeyCard = new RoundedCardPanel { Size = new Size(760, 286), Margin = new Padding(0, 0, 0, 12) };
        var hotKeyTitle = new Label { Text = "全局快捷键与冲突处理", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };
        var hk1Label = new Label { Text = "快捷隐藏当前窗口：", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 52), AutoSize = true };
        _hotKeyHideActiveBox = new TextBox { Location = new Point(172, 48), Width = 180, Text = AppSettings.DefaultHotKeyHideActive };

        var hkModeLabel = new Label { Text = "快捷隐藏默认模式：", ForeColor = UiTheme.TextSecondary, Location = new Point(372, 52), AutoSize = true };
        _hotKeyHideModeCombo = new ComboBox
        {
            Location = new Point(502, 48),
            Width = 236,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _hotKeyHideModeCombo.Items.AddRange(new object[] { "仅隐藏任务栏图标（推荐，窗口保持显示）", "完全隐藏窗口到后台" });
        _hotKeyHideModeCombo.SelectedIndex = 0;

        var hk2Label = new Label { Text = "快速切换无任务栏窗口：", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 92), AutoSize = true };
        _hotKeyOpenRestoreBox = new TextBox { Location = new Point(172, 88), Width = 180, Text = AppSettings.DefaultHotKeyOpenRestoreList };

        var hk3Label = new Label { Text = "恢复全部受控窗口：", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 132), AutoSize = true };
        _hotKeyRestoreAllBox = new TextBox { Location = new Point(172, 128), Width = 180, Text = AppSettings.DefaultHotKeyRestoreAll };

        var hk4Label = new Label { Text = "显示/隐藏主界面：", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 172), AutoSize = true };
        _hotKeyToggleMainBox = new TextBox { Location = new Point(172, 168), Width = 180, Text = AppSettings.DefaultHotKeyToggleMainWindow };

        _saveHotKeysButton = new FluentPillButton
        {
            Text = "保存并应用快捷键",
            Variant = PillButtonVariant.Primary,
            Location = new Point(372, 165),
            Size = new Size(150, 32),
            CornerRadius = 10
        };
        _saveHotKeysButton.Click += SaveHotKeysButton_Click;

        _hotKeyStatusLabel = new Label
        {
            Location = new Point(18, 214),
            Size = new Size(720, 56),
            ForeColor = UiTheme.TextSecondary,
            Text = "格式示例：Ctrl+Alt+H、Ctrl+Alt+R、Ctrl+Alt+T（留空则禁用该项）"
        };

        hotKeyCard.Controls.AddRange(new Control[]
        {
            hotKeyTitle, hk1Label, _hotKeyHideActiveBox, hkModeLabel, _hotKeyHideModeCombo,
            hk2Label, _hotKeyOpenRestoreBox,
            hk3Label, _hotKeyRestoreAllBox,
            hk4Label, _hotKeyToggleMainBox,
            _saveHotKeysButton, _hotKeyStatusLabel
        });

        // Card 2B: Desktop & Start Menu Shortcuts
        var shortcutCard = new RoundedCardPanel { Size = new Size(760, 140), Margin = new Padding(0, 0, 0, 12) };
        var shortcutTitle = new Label { Text = "桌面与开始菜单快捷方式", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };
        _shortcutStatusLabel = new Label { Text = "快捷方式状态加载中...", ForeColor = UiTheme.TextSecondary, Location = new Point(18, 48), Size = new Size(720, 24), AutoEllipsis = true };

        _desktopShortcutButton = new FluentPillButton
        {
            Text = "创建桌面快捷方式",
            IconKind = VectorIconKind.Plus,
            Variant = PillButtonVariant.Primary,
            Location = new Point(18, 86),
            Size = new Size(166, 34),
            CornerRadius = 10
        };
        _desktopShortcutButton.Click += DesktopShortcutButton_Click;

        _startMenuShortcutButton = new FluentPillButton
        {
            Text = "创建开始菜单快捷方式",
            IconKind = VectorIconKind.Plus,
            Variant = PillButtonVariant.Secondary,
            Location = new Point(196, 86),
            Size = new Size(184, 34),
            CornerRadius = 10
        };
        _startMenuShortcutButton.Click += StartMenuShortcutButton_Click;

        shortcutCard.Controls.AddRange(new Control[] { shortcutTitle, _shortcutStatusLabel, _desktopShortcutButton, _startMenuShortcutButton });

        // Card 3: Config, Logs & Rollback
        var configCard = new RoundedCardPanel { Size = new Size(760, 140), Margin = new Padding(0, 0, 0, 12) };
        var configTitle = new Label { Text = "配置、日志与安全回滚", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };
        _configPathValueLabel = new Label { Text = string.Empty, ForeColor = UiTheme.TextSecondary, Location = new Point(18, 48), Size = new Size(720, 24), AutoEllipsis = true };

        _openConfigFolderButton = new FluentPillButton { Text = "打开配置目录", IconKind = VectorIconKind.ExternalLink, Variant = PillButtonVariant.Secondary, Location = new Point(18, 86), Size = new Size(134, 34), CornerRadius = 10 };
        _openConfigFolderButton.Click += OpenConfigFolderButton_Click;

        _openLogsFolderButton = new FluentPillButton { Text = "打开日志目录", IconKind = VectorIconKind.ExternalLink, Variant = PillButtonVariant.Secondary, Location = new Point(164, 86), Size = new Size(134, 34), CornerRadius = 10 };
        _openLogsFolderButton.Click += OpenLogsFolderButton_Click;

        _resetConfigButton = new FluentPillButton { Text = "重置默认配置（自动备份）", Variant = PillButtonVariant.Danger, Location = new Point(310, 86), Size = new Size(188, 34), CornerRadius = 10 };
        _resetConfigButton.Click += ResetConfigButton_Click;

        configCard.Controls.AddRange(new Control[] { configTitle, _configPathValueLabel, _openConfigFolderButton, _openLogsFolderButton, _resetConfigButton });

        // Card 4: System tray & security boundary
        var systemCard = new RoundedCardPanel { Size = new Size(760, 152), Margin = new Padding(0) };
        var systemTitle = new Label { Text = "Windows 通知区域与安全边界", Font = UiTheme.CreateFont(10.5F, FontStyle.Bold), ForeColor = UiTheme.TextPrimary, Location = new Point(18, 14), AutoSize = true };
        var systemDesc = new Label
        {
            Text = "TaskbarGhost 仅管理窗口显示与任务栏按钮状态：无 DLL 注入、不修改系统或第三方文件、不终止目标进程、不自动提权，正常退出时自动恢复全部受控窗口，异常崩溃后下次启动自动尝试恢复。",
            ForeColor = UiTheme.TextSecondary,
            Location = new Point(18, 46),
            Size = new Size(720, 44)
        };
        _openWindowsTaskbarSettingsButton = new FluentPillButton
        {
            Text = "打开 Windows 任务栏与通知区域设置",
            IconKind = VectorIconKind.ExternalLink,
            Variant = PillButtonVariant.Secondary,
            Location = new Point(18, 100),
            Size = new Size(256, 34),
            CornerRadius = 10
        };
        _openWindowsTaskbarSettingsButton.Click += OpenWindowsTaskbarSettingsButton_Click;

        systemCard.Controls.AddRange(new Control[] { systemTitle, systemDesc, _openWindowsTaskbarSettingsButton });

        stack.Controls.Add(scanCard);
        stack.Controls.Add(selfHideCard);
        stack.Controls.Add(hotKeyCard);
        stack.Controls.Add(shortcutCard);
        stack.Controls.Add(configCard);
        stack.Controls.Add(systemCard);
        _settingsPage.Controls.Add(stack);

        _pageContainerPanel.Controls.Add(_settingsPage);
    }
}
