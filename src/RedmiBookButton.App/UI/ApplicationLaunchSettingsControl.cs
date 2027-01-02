using System.Drawing;
using System.Windows.Forms;
using RedmiBookButton.App.Applications;
using RedmiBookButton.Core.Configuration;

namespace RedmiBookButton.App.UI;

public sealed class ApplicationLaunchSettingsControl : UserControl
{
    private readonly ComboBox _installedApplications;
    private readonly Button _browseButton;
    private readonly Label _targetLabel;
    private ApplicationLaunchSettings? _selectedTarget;
    private bool _loadingControls;

    public ApplicationLaunchSettingsControl(IInstalledApplicationCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        _installedApplications = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(InstalledApplication.DisplayName)
        };
        foreach (var application in catalog.GetApplications())
        {
            _installedApplications.Items.Add(application);
        }

        _browseButton = new Button { Text = "自定义…", AutoSize = true };
        _targetLabel = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(600, 0),
            Text = "未配置启动目标"
        };

        _installedApplications.SelectedIndexChanged += OnInstalledApplicationSelected;
        _browseButton.Click += (_, _) => BrowseForExecutable();
        BuildLayout();
    }

    public void LoadTarget(ApplicationLaunchSettings? target)
    {
        _loadingControls = true;
        _selectedTarget = target;
        _installedApplications.SelectedIndex = target is { TargetKind: ApplicationLaunchTargetKind.StartMenuShortcut }
            ? FindShortcutIndex(target.TargetPath)
            : -1;
        _loadingControls = false;
        RefreshTargetLabel();
    }

    public bool TryGetTarget(out ApplicationLaunchSettings? target, out string? error)
    {
        target = _selectedTarget;
        error = null;
        if (target is not null && string.IsNullOrWhiteSpace(target.TargetPath))
        {
            _selectedTarget = null;
            target = null;
            RefreshTargetLabel();
        }

        return true;
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(12)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(CreateFieldLabel("已安装程序"), 0, 0);
        layout.Controls.Add(_installedApplications, 1, 0);
        layout.Controls.Add(CreateFieldLabel("自定义程序"), 0, 1);
        layout.Controls.Add(_browseButton, 1, 1);
        layout.Controls.Add(CreateFieldLabel("当前目标"), 0, 2);
        layout.Controls.Add(_targetLabel, 1, 2);
        Controls.Add(layout);
    }

    private void OnInstalledApplicationSelected(object? sender, EventArgs e)
    {
        if (_loadingControls || _installedApplications.SelectedItem is not InstalledApplication application)
        {
            return;
        }

        _selectedTarget = application.LaunchSettings;
        RefreshTargetLabel();
    }

    private void BrowseForExecutable()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择要启动的应用程序",
            Filter = "应用程序 (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };

        var owner = FindForm();
        var result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        if (result != DialogResult.OK)
        {
            return;
        }

        _loadingControls = true;
        _installedApplications.SelectedIndex = -1;
        _selectedTarget = new ApplicationLaunchSettings(dialog.FileName, ApplicationLaunchTargetKind.Executable);
        _loadingControls = false;
        RefreshTargetLabel();
    }

    private int FindShortcutIndex(string shortcutPath)
    {
        for (var index = 0; index < _installedApplications.Items.Count; index++)
        {
            if (_installedApplications.Items[index] is InstalledApplication application
                && string.Equals(application.LaunchSettings.TargetPath, shortcutPath, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private void RefreshTargetLabel()
    {
        if (_selectedTarget is null)
        {
            _targetLabel.Text = "未配置启动目标";
            return;
        }

        var targetName = Path.GetFileName(_selectedTarget.TargetPath);
        _targetLabel.Text = File.Exists(_selectedTarget.TargetPath)
            ? targetName
            : $"{targetName}（文件不存在）";
    }

    private static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Anchor = AnchorStyles.Left,
        Padding = new Padding(0, 6, 8, 6)
    };
}
