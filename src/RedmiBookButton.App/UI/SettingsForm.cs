using System.Drawing;
using System.Windows.Forms;
using RedmiBookButton.App.Applications;
using RedmiBookButton.App.Startup;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.UI;

public sealed class SettingsForm : Form
{
    private readonly ModeCoordinator _modeCoordinator;
    private readonly StartupRegistrationService _startupRegistration;
    private readonly List<ModeProfile> _draftModes;
    private readonly TabControl _tabs;
    private readonly ListBox _modeList;
    private readonly TextBox _modeName;
    private readonly Button _renameModeButton;
    private readonly Button _deleteModeButton;
    private readonly Button _activateModeButton;
    private readonly KeyMappingEditorControl _mappingEditor;
    private readonly ApplicationLaunchSettingsControl _applicationLaunchSettings;
    private readonly ComboBox _shortPressAction;
    private readonly NumericUpDown _longPressThreshold;
    private readonly CheckBox _startWithWindows;
    private readonly Label _warningLabel;
    private readonly Label _warningTitleLabel;
    private readonly Label _saveStatusLabel;
    private AppSettings _draftSettings;
    private string? _editingModeId;
    private bool _requiresExplicitSave;
    private bool _loadingControls;

    public SettingsForm(
        AppSettings settings,
        bool requiresExplicitSave,
        string? loadWarning,
        ModeCoordinator modeCoordinator,
        StartupRegistrationService startupRegistration,
        IInstalledApplicationCatalog applicationCatalog)
    {
        _draftSettings = settings ?? throw new ArgumentNullException(nameof(settings));
        _requiresExplicitSave = requiresExplicitSave;
        _modeCoordinator = modeCoordinator ?? throw new ArgumentNullException(nameof(modeCoordinator));
        _startupRegistration = startupRegistration ?? throw new ArgumentNullException(nameof(startupRegistration));
        _applicationLaunchSettings = new ApplicationLaunchSettingsControl(applicationCatalog);
        _draftModes = settings.Modes.ToList();

        Text = "Redmi Book Button 设置";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(780, 520);
        Size = new Size(900, 620);

        _tabs = new TabControl { Dock = DockStyle.Fill };
        _modeList = new ListBox { Dock = DockStyle.Fill, DisplayMember = nameof(ModeProfile.Name) };
        _modeName = new TextBox { Dock = DockStyle.Fill };
        _renameModeButton = new Button { Text = "应用名称", AutoSize = true };
        _deleteModeButton = new Button { Text = "删除模式", AutoSize = true };
        _activateModeButton = new Button { Text = "设为当前模式", AutoSize = true };
        _mappingEditor = new KeyMappingEditorControl { Dock = DockStyle.Fill };
        _shortPressAction = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
        _longPressThreshold = new NumericUpDown { Minimum = 100, Maximum = 5000, Increment = 50, Width = 140 };
        _startWithWindows = new CheckBox { Text = "登录 Windows 后自动启动", AutoSize = true };
        _warningLabel = new Label
        {
            AutoSize = true,
            ForeColor = Color.DarkOrange,
            MaximumSize = new Size(760, 0),
            Text = requiresExplicitSave
                ? loadWarning ?? "配置需要恢复；原文件保留，点击“保存”后才会写入新配置。"
                : loadWarning ?? string.Empty
        };
        _warningTitleLabel = CreateFieldLabel("配置提示");
        _warningTitleLabel.Visible = !string.IsNullOrWhiteSpace(_warningLabel.Text);
        _saveStatusLabel = new Label { AutoSize = true, Padding = new Padding(6, 8, 12, 0) };

        BuildGeneralPage();
        BuildModesPage();
        BuildApplicationLaunchPage();
        BuildRootLayout();
        BindSettings(settings);
    }

    public event Action<AppSettings, ModeSwitchResult>? SettingsSaved;

    public event Action<ModeSwitchResult>? ModeSwitchCompleted;

    private void BuildRootLayout()
    {
        var saveButton = new Button { Text = "保存", AutoSize = true };
        saveButton.Click += (_, _) => SaveSettings(_modeCoordinator.ActiveMode.Id, showModeToast: false);
        var closeButton = new Button { Text = "关闭", AutoSize = true };
        closeButton.Click += (_, _) => Close();

        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(8)
        };
        footer.Controls.Add(closeButton);
        footer.Controls.Add(saveButton);
        footer.Controls.Add(_saveStatusLabel);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(_tabs, 0, 0);
        root.Controls.Add(footer, 0, 1);
        Controls.Add(root);
    }

    private void BuildGeneralPage()
    {
        var page = new TabPage("常规");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 5,
            Padding = new Padding(16)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        _shortPressAction.Items.Add(new ActionOption(ShortPressAction.None, "不执行"));
        _shortPressAction.Items.Add(new ActionOption(ShortPressAction.CycleModes, "循环切换模式"));
        _shortPressAction.Items.Add(new ActionOption(ShortPressAction.LaunchApplication, "启动配置的应用"));

        layout.Controls.Add(CreateFieldLabel("短按动作"), 0, 0);
        layout.Controls.Add(_shortPressAction, 1, 0);
        layout.Controls.Add(CreateFieldLabel("长按阈值（毫秒）"), 0, 1);
        layout.Controls.Add(_longPressThreshold, 1, 1);
        layout.Controls.Add(CreateFieldLabel("启动"), 0, 2);
        layout.Controls.Add(_startWithWindows, 1, 2);
        layout.Controls.Add(CreateFieldLabel("说明"), 0, 3);
        layout.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(600, 0),
            Text = "启用键位映射模式时，可能与 PowerToys Keyboard Manager 等全局重映射工具冲突。默认无映射模式不会启用本工具的重映射钩子。"
        }, 1, 3);

        _warningLabel.Visible = !string.IsNullOrWhiteSpace(_warningLabel.Text);
        layout.Controls.Add(_warningTitleLabel, 0, 4);
        layout.Controls.Add(_warningLabel, 1, 4);

        page.Controls.Add(layout);
        _tabs.TabPages.Add(page);
    }

    private void BuildApplicationLaunchPage()
    {
        var page = new TabPage("应用启动");
        _applicationLaunchSettings.Dock = DockStyle.Fill;
        page.Controls.Add(_applicationLaunchSettings);
        _tabs.TabPages.Add(page);
    }

    private void BuildModesPage()
    {
        var page = new TabPage("模式与键位映射");
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var modePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(0, 0, 8, 0)
        };
        modePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        modePanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var modeButtons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(4)
        };
        var addButton = new Button { Text = "新增", Width = 210, Height = 32 };
        addButton.Click += (_, _) => AddMode();
        _deleteModeButton.Width = 210;
        _deleteModeButton.Height = 32;
        _activateModeButton.Width = 210;
        _activateModeButton.Height = 32;
        _deleteModeButton.Click += (_, _) => DeleteSelectedMode();
        _activateModeButton.Click += (_, _) => ActivateSelectedMode();
        modeButtons.Controls.Add(addButton);
        modeButtons.Controls.Add(_deleteModeButton);
        modeButtons.Controls.Add(_activateModeButton);

        modePanel.Controls.Add(_modeList, 0, 0);
        modePanel.Controls.Add(modeButtons, 0, 1);
        layout.Controls.Add(modePanel, 0, 0);

        var editorLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(8)
        };
        editorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var nameRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false
        };
        nameRow.Controls.Add(new Label { Text = "模式名称", AutoSize = true, Padding = new Padding(0, 7, 8, 0) });
        _modeName.Width = 250;
        nameRow.Controls.Add(_modeName);
        _renameModeButton.Click += (_, _) => RenameSelectedMode();
        nameRow.Controls.Add(_renameModeButton);

        editorLayout.Controls.Add(nameRow, 0, 0);
        editorLayout.Controls.Add(_mappingEditor, 0, 1);
        layout.Controls.Add(editorLayout, 1, 0);

        _modeList.SelectedIndexChanged += OnModeSelectionChanged;
        page.Controls.Add(layout);
        _tabs.TabPages.Add(page);
    }

    private void BindSettings(AppSettings settings)
    {
        _loadingControls = true;
        _draftModes.Clear();
        _draftModes.AddRange(settings.Modes);
        _longPressThreshold.Value = Math.Clamp(settings.LongPressThresholdMs, (int)_longPressThreshold.Minimum, (int)_longPressThreshold.Maximum);
        _shortPressAction.SelectedItem = _shortPressAction.Items
            .Cast<ActionOption>()
            .First(option => option.Action == settings.ShortPressAction);
        _applicationLaunchSettings.LoadTarget(settings.ApplicationLaunch);
        _startWithWindows.Checked = _startupRegistration.IsEnabled;
        _loadingControls = false;

        RefreshModeList(_modeCoordinator.ActiveMode.Id);
    }

    private void RefreshModeList(string? selectedModeId)
    {
        _loadingControls = true;
        _modeList.DataSource = null;
        _modeList.DataSource = _draftModes.ToList();
        _modeList.DisplayMember = nameof(ModeProfile.Name);
        _modeList.SelectedIndex = _draftModes.FindIndex(mode => mode.Id == selectedModeId);
        _loadingControls = false;
        LoadSelectedMode();
    }

    private void OnModeSelectionChanged(object? sender, EventArgs e)
    {
        if (_loadingControls)
        {
            return;
        }

        var selected = _modeList.SelectedItem as ModeProfile;
        if (selected is null)
        {
            return;
        }

        if (!TrySaveCurrentModeDraft(out var error))
        {
            MessageBox.Show(this, error, "无法切换编辑模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _loadingControls = true;
            _modeList.SelectedIndex = _draftModes.FindIndex(mode => mode.Id == _editingModeId);
            _loadingControls = false;
            return;
        }

        LoadSelectedMode();
    }

    private void LoadSelectedMode()
    {
        var mode = _modeList.SelectedItem as ModeProfile;
        if (mode is null)
        {
            _editingModeId = null;
            _modeName.Text = string.Empty;
            _mappingEditor.LoadMappings(Array.Empty<KeyMapping>());
            _mappingEditor.SetReadOnly(true);
            _renameModeButton.Enabled = false;
            _deleteModeButton.Enabled = false;
            _activateModeButton.Enabled = false;
            return;
        }

        _editingModeId = mode.Id;
        _modeName.Text = mode.Name;
        _mappingEditor.LoadMappings(mode.Features.KeyboardMapping.Mappings);
        var isDefault = mode.Id == ModeProfile.DefaultId;
        _mappingEditor.SetReadOnly(isDefault);
        _modeName.ReadOnly = isDefault;
        _renameModeButton.Enabled = !isDefault;
        _deleteModeButton.Enabled = !isDefault;
        _activateModeButton.Enabled = true;
    }

    private void AddMode()
    {
        if (!TrySaveCurrentModeDraft(out var error))
        {
            MessageBox.Show(this, error, "无法新增模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var number = _draftModes.Count(mode => mode.Id != ModeProfile.DefaultId);
        var mode = new ModeProfile(
            $"mode-{Guid.NewGuid():N}",
            $"模式 {number + 1}",
            new ModeFeatureSettings(new KeyboardMappingSettings(Array.Empty<KeyMapping>())));
        _draftModes.Add(mode);
        RefreshModeList(mode.Id);
    }

    private void RenameSelectedMode()
    {
        if (!TrySaveCurrentModeDraft(out var error))
        {
            MessageBox.Show(this, error, "无法重命名模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var name = _modeName.Text.Trim();
        var index = _draftModes.FindIndex(candidate => candidate.Id == _editingModeId);
        if (index < 0 || _draftModes[index].Id == ModeProfile.DefaultId)
        {
            return;
        }

        var mode = _draftModes[index];
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show(this, "模式名称不能为空。", "无法重命名模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_draftModes.Any(candidate => candidate.Id != mode.Id && string.Equals(candidate.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show(this, "模式名称已存在。", "无法重命名模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _draftModes[index] = mode with { Name = name };
        RefreshModeList(mode.Id);
    }

    private void DeleteSelectedMode()
    {
        var mode = _modeList.SelectedItem as ModeProfile;
        if (mode is null || mode.Id == ModeProfile.DefaultId)
        {
            MessageBox.Show(this, "默认模式不能删除。", "无法删除模式", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!TrySaveCurrentModeDraft(out var error))
        {
            MessageBox.Show(this, error, "无法删除模式", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _draftModes.RemoveAll(candidate => candidate.Id == mode.Id);
        RefreshModeList(ModeProfile.DefaultId);
    }

    private void ActivateSelectedMode()
    {
        var mode = _modeList.SelectedItem as ModeProfile;
        if (mode is null)
        {
            return;
        }

        SaveSettings(mode.Id, showModeToast: true);
    }

    private bool TrySaveCurrentModeDraft(out string? error)
    {
        error = string.Empty;
        if (_editingModeId is null)
        {
            return true;
        }

        var index = _draftModes.FindIndex(mode => mode.Id == _editingModeId);
        if (index < 0)
        {
            return true;
        }

        var mode = _draftModes[index];
        if (mode.Id == ModeProfile.DefaultId)
        {
            return true;
        }

        var name = _modeName.Text.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            error = "模式名称不能为空。";
            return false;
        }

        if (!_mappingEditor.TryGetMappings(out var mappings, out error))
        {
            return false;
        }

        _draftModes[index] = mode with
        {
            Name = name,
            Features = mode.Features with { KeyboardMapping = new KeyboardMappingSettings(mappings) }
        };
        return true;
    }

    private void SaveSettings(string activeModeId, bool showModeToast)
    {
        if (!TrySaveCurrentModeDraft(out var error))
        {
            MessageBox.Show(this, error, "无法保存设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (!_draftModes.Any(mode => mode.Id == activeModeId))
        {
            activeModeId = ModeProfile.DefaultId;
        }

        if (!_applicationLaunchSettings.TryGetTarget(out var applicationLaunch, out error))
        {
            MessageBox.Show(this, error, "无法保存应用启动设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var selectedAction = _shortPressAction.SelectedItem as ActionOption;
        var updated = _draftSettings with
        {
            ActiveModeId = activeModeId,
            ShortPressAction = selectedAction?.Action ?? ShortPressAction.CycleModes,
            LongPressThresholdMs = (int)_longPressThreshold.Value,
            Modes = _draftModes.ToArray(),
            ApplicationLaunch = applicationLaunch
        };
        var errors = SettingsValidator.Validate(updated);
        if (errors.Count != 0)
        {
            MessageBox.Show(this, string.Join(Environment.NewLine, errors), "配置无效", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var result = _modeCoordinator.UpdateSettingsAfterExplicitSave(updated);
        if (!result.Applied)
        {
            MessageBox.Show(this, result.Warning ?? "模式应用失败。", "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        _draftSettings = updated with { ActiveModeId = result.ActiveMode.Id };
        _requiresExplicitSave = !result.Persisted;
        _warningLabel.Text = _requiresExplicitSave
            ? result.Warning ?? "当前会话设置未持久化。"
            : string.Empty;
        _warningLabel.Visible = !string.IsNullOrWhiteSpace(_warningLabel.Text);
        _warningTitleLabel.Visible = _warningLabel.Visible;
        _draftModes.Clear();
        _draftModes.AddRange(_draftSettings.Modes);
        RefreshModeList(result.ActiveMode.Id);

        try
        {
            if (_startupRegistration.IsEnabled != _startWithWindows.Checked)
            {
                _startupRegistration.SetEnabled(_startWithWindows.Checked);
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, $"设置登录启动失败：{exception.Message}", "启动设置", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        _saveStatusLabel.Text = result.Persisted ? "设置已保存" : "设置未保存";
        _saveStatusLabel.ForeColor = result.Persisted ? Color.SeaGreen : Color.DarkOrange;
        SettingsSaved?.Invoke(_draftSettings, result);
        if (showModeToast)
        {
            ModeSwitchCompleted?.Invoke(result);
        }

        if (!result.Persisted)
        {
            MessageBox.Show(this, result.Warning ?? "本次设置未保存到磁盘。", "设置未持久化", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Padding = new Padding(0, 6, 8, 6)
    };

    private sealed record ActionOption(ShortPressAction Action, string Name)
    {
        public override string ToString() => Name;
    }
}
