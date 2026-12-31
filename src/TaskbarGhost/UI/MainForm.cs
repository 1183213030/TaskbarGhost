using TaskbarGhost.Core;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

public partial class MainForm : Form
{
    private readonly WindowDiscoveryService _windowDiscoveryService = new();
    private readonly BindingSource _windowBindingSource = new();

    public MainForm()
    {
        InitializeComponent();
        _windowGrid.DataSource = _windowBindingSource;
        RefreshWindows();
    }

    private void RefreshButton_Click(object? sender, EventArgs e) => RefreshWindows();

    private void RefreshWindows()
    {
        IReadOnlyList<WindowInfo> windows = _windowDiscoveryService.DiscoverWindows();
        _windowBindingSource.DataSource = windows.ToList();
        _statusLabel.Text = $"发现 {windows.Count} 个可见顶层窗口";
    }
}
