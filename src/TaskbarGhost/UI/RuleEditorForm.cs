using TaskbarGhost.Core;
using TaskbarGhost.Models;

namespace TaskbarGhost.UI;

internal sealed class RuleEditorForm : Form
{
    private readonly ComboBox _runningAppCombo;
    private readonly TextBox _processNameBox;
    private readonly TextBox _executablePathBox;
    private readonly TextBox _profileFilterBox;
    private readonly TextBox _titleOrTabKeywordBox;
    private readonly ComboBox _modeCombo;
    private readonly CheckBox _enabledCheckBox;
    private readonly CheckBox _autoApplyCheckBox;
    private readonly Label _validationLabel;
    private readonly string _ruleId;
    private readonly List<WindowInfo> _runningApps;

    public RuleEditorForm(IReadOnlyList<WindowInfo> runningWindows, WindowRule? existingRule = null)
    {
        _ruleId = existingRule?.Id ?? Guid.NewGuid().ToString("N");
        _runningApps = runningWindows
            .GroupBy(static w => $"{(string.IsNullOrWhiteSpace(w.ExecutablePath) ? w.ProcessName : w.ExecutablePath)}|{w.ProfileName}", StringComparer.OrdinalIgnoreCase)
            .Select(static g => g.First())
            .OrderBy(static w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static w => w.ProfileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Text = existingRule is null ? "新建软件规则" : "编辑软件规则";
        BackColor = UiTheme.CanvasBackground;
        Font = UiTheme.CreateFont(9F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 466);

        var card = new RoundedCardPanel
        {
            Location = new Point(16, 16),
            Size = new Size(528, 386),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };

        var pickerLabel = new Label { Text = "从正在运行的软件 / 浏览器配置快速选择", Location = new Point(18, 16), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _runningAppCombo = new ComboBox
        {
            Location = new Point(18, 38),
            Size = new Size(492, 26),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _runningAppCombo.Items.Add("（手动输入或浏览可执行文件）");
        foreach (var app in _runningApps)
        {
            var profileSuffix = string.IsNullOrWhiteSpace(app.ProfileName) ? string.Empty : $" [{app.ProfileName}]";
            var pathSuffix = string.IsNullOrWhiteSpace(app.ExecutablePath) ? "（路径不可读）" : app.ExecutablePath;
            _runningAppCombo.Items.Add($"{app.ProcessName}{profileSuffix}  -  {pathSuffix}");
        }
        _runningAppCombo.SelectedIndex = 0;
        _runningAppCombo.SelectedIndexChanged += RunningAppCombo_SelectedIndexChanged;

        var procLabel = new Label { Text = "进程名称（不含 .exe 亦可）", Location = new Point(18, 76), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _processNameBox = new TextBox
        {
            Location = new Point(18, 98),
            Size = new Size(220, 26),
            Text = existingRule?.ProcessName ?? string.Empty
        };

        var modeLabel = new Label { Text = "目标管理模式", Location = new Point(256, 76), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _modeCombo = new ComboBox
        {
            Location = new Point(256, 98),
            Size = new Size(254, 26),
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        _modeCombo.Items.AddRange(new object[] { "仅隐藏任务栏 (TaskbarOnly)", "隐藏窗口到后台 (HideWindow)", "正常显示 (Normal)" });
        _modeCombo.SelectedIndex = existingRule?.Mode switch
        {
            WindowDisplayMode.HideWindow => 1,
            WindowDisplayMode.Normal => 2,
            _ => 0
        };

        var pathLabel = new Label { Text = "可执行文件完整路径（启用自动应用时必填，防止误匹配同名程序）", Location = new Point(18, 136), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _executablePathBox = new TextBox
        {
            Location = new Point(18, 158),
            Size = new Size(406, 26),
            Text = existingRule?.ExecutablePath ?? string.Empty
        };

        var browseButton = new FluentPillButton
        {
            Text = "浏览...",
            Location = new Point(432, 155),
            Size = new Size(78, 30),
            CornerRadius = 10
        };
        browseButton.Click += BrowseButton_Click;

        var profileLabel = new Label { Text = "浏览器配置名筛选（可选，如 xi / lin / Profile2）", Location = new Point(18, 198), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _profileFilterBox = new TextBox
        {
            Location = new Point(18, 220),
            Size = new Size(236, 26),
            Text = existingRule?.ProfileFilter ?? string.Empty
        };

        var tabKeywordLabel = new Label { Text = "标题 / 标签页 / URL 关键词（可选）", Location = new Point(268, 198), AutoSize = true, ForeColor = UiTheme.TextSecondary };
        _titleOrTabKeywordBox = new TextBox
        {
            Location = new Point(268, 220),
            Size = new Size(242, 26),
            Text = existingRule?.TitleOrTabKeyword ?? string.Empty
        };

        _enabledCheckBox = new CheckBox
        {
            Text = "启用此规则",
            Location = new Point(18, 264),
            AutoSize = true,
            Checked = existingRule?.Enabled ?? true
        };

        _autoApplyCheckBox = new CheckBox
        {
            Text = "发现新窗口时自动应用（需校验完整路径）",
            Location = new Point(140, 264),
            AutoSize = true,
            Checked = existingRule?.AutoApply ?? true
        };

        _validationLabel = new Label
        {
            Location = new Point(18, 302),
            Size = new Size(492, 68),
            ForeColor = UiTheme.DangerRed,
            Text = string.Empty
        };

        card.Controls.AddRange(new Control[]
        {
            pickerLabel, _runningAppCombo,
            procLabel, _processNameBox,
            modeLabel, _modeCombo,
            pathLabel, _executablePathBox, browseButton,
            profileLabel, _profileFilterBox,
            tabKeywordLabel, _titleOrTabKeywordBox,
            _enabledCheckBox, _autoApplyCheckBox,
            _validationLabel
        });

        var saveButton = new FluentPillButton
        {
            Text = "保存规则",
            Variant = PillButtonVariant.Primary,
            Location = new Point(340, 416),
            Size = new Size(98, 34),
            CornerRadius = 16
        };
        saveButton.Click += SaveButton_Click;

        var cancelButton = new FluentPillButton
        {
            Text = "取消",
            Variant = PillButtonVariant.Secondary,
            Location = new Point(448, 416),
            Size = new Size(96, 34),
            CornerRadius = 16
        };
        cancelButton.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.Add(card);
        Controls.Add(saveButton);
        Controls.Add(cancelButton);
    }

    public WindowRule? ResultRule { get; private set; }

    private void RunningAppCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        var index = _runningAppCombo.SelectedIndex - 1;
        if (index < 0 || index >= _runningApps.Count)
        {
            return;
        }

        var selected = _runningApps[index];
        _processNameBox.Text = selected.ProcessName;
        _executablePathBox.Text = selected.ExecutablePath;
        _profileFilterBox.Text = selected.ProfileName;
        _validationLabel.Text = string.Empty;
    }

    private void BrowseButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择目标软件可执行文件",
            Filter = "可执行文件 (*.exe)|*.exe|所有文件 (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _executablePathBox.Text = dialog.FileName;
            if (string.IsNullOrWhiteSpace(_processNameBox.Text))
            {
                _processNameBox.Text = Path.GetFileNameWithoutExtension(dialog.FileName);
            }
            _validationLabel.Text = string.Empty;
        }
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        var processName = RuleEngine.NormalizeProcessName(_processNameBox.Text);
        var executablePath = RuleEngine.NormalizePath(_executablePathBox.Text);

        if (string.IsNullOrWhiteSpace(processName) && !string.IsNullOrWhiteSpace(executablePath))
        {
            processName = Path.GetFileNameWithoutExtension(executablePath);
        }

        if (string.IsNullOrWhiteSpace(processName) && string.IsNullOrWhiteSpace(executablePath))
        {
            _validationLabel.Text = "请填写进程名称或选择完整可执行文件路径。";
            return;
        }

        if (_autoApplyCheckBox.Checked && string.IsNullOrWhiteSpace(executablePath))
        {
            _validationLabel.Text = "安全规则要求：启用“自动应用”时必须提供完整可执行文件路径，避免误操作同名程序。若仅需按进程名手动应用，请取消勾选“自动应用”。";
            return;
        }

        var mode = _modeCombo.SelectedIndex switch
        {
            1 => WindowDisplayMode.HideWindow,
            2 => WindowDisplayMode.Normal,
            _ => WindowDisplayMode.TaskbarOnly
        };

        ResultRule = new WindowRule
        {
            Id = _ruleId,
            ProcessName = processName,
            ExecutablePath = executablePath,
            ProfileFilter = _profileFilterBox.Text.Trim(),
            TitleOrTabKeyword = _titleOrTabKeywordBox.Text.Trim(),
            Mode = mode,
            Enabled = _enabledCheckBox.Checked,
            AutoApply = _autoApplyCheckBox.Checked
        };

        DialogResult = DialogResult.OK;
        Close();
    }
}
