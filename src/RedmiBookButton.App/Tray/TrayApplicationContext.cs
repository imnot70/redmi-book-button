using System.Drawing;
using System.Windows.Forms;
using RedmiBookButton.App.Applications;
using RedmiBookButton.App.Input;
using RedmiBookButton.App.Startup;
using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Configuration;
using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.Tray;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore = new();
    private readonly string _settingsPath;
    private readonly ModeCoordinator _modeCoordinator;
    private readonly KeyboardRemappingController _remappingController;
    private readonly LowLevelKeyboardHook _keyboardHook;
    private readonly StartupRegistrationService _startupRegistration = new();
    private readonly ShortPressActionDispatcher _shortPressActionDispatcher;
    private readonly IInstalledApplicationCatalog _applicationCatalog;
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _contextMenu;
    private readonly ToolStripMenuItem _modeMenuItem;
    private readonly Icon _activeIcon;
    private readonly Icon _inactiveIcon;
    private readonly ModeToastForm _modeToast = new();
    private readonly string? _loadWarning;
    private RawInputHost? _rawInputHost;
    private SettingsForm? _settingsForm;
    private AppSettings _settings;
    private bool _requiresExplicitSave;
    private bool _isClosing;

    public TrayApplicationContext(
        ShortPressActionDispatcher shortPressActionDispatcher,
        IInstalledApplicationCatalog applicationCatalog)
    {
        _shortPressActionDispatcher = shortPressActionDispatcher
            ?? throw new ArgumentNullException(nameof(shortPressActionDispatcher));
        _applicationCatalog = applicationCatalog
            ?? throw new ArgumentNullException(nameof(applicationCatalog));
        _settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RedmiBookButton",
            "settings.json");

        var loadResult = _settingsStore.LoadOrDefault(_settingsPath);
        _settings = loadResult.Settings;
        _requiresExplicitSave = loadResult.RequiresExplicitSave;
        _loadWarning = loadResult.Warning;

        var engine = new KeyboardMappingEngine();
        _keyboardHook = new LowLevelKeyboardHook();
        var output = new SendInputKeyboardSink();
        _remappingController = new KeyboardRemappingController(engine, _keyboardHook, output);
        _keyboardHook.SetProcessor(_remappingController.Process);

        var keyboardFeature = new KeyboardMappingFeatureHandler(_remappingController);
        var modeManager = new ModeManager(_settings, new[] { keyboardFeature });
        _modeCoordinator = new ModeCoordinator(
            modeManager,
            _settingsStore,
            _settings,
            _settingsPath,
            _requiresExplicitSave);

        _contextMenu = BuildContextMenu(out _modeMenuItem);
        _activeIcon = LoadTrayIcon(TrayModePresentation.ActiveIconFileName);
        _inactiveIcon = LoadTrayIcon(TrayModePresentation.InactiveIconFileName);
        var initialPresentation = TrayModePresentation.FromMode(_modeCoordinator.ActiveMode);
        _notifyIcon = new NotifyIcon
        {
            Icon = initialPresentation.IsCustomMode ? _activeIcon : _inactiveIcon,
            Text = initialPresentation.ToolTipText,
            ContextMenuStrip = _contextMenu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => OpenSettings();

        TryStartRawInput();
        var initialMode = _modeCoordinator.ApplyStartupMode();
        ApplyModeResult(initialMode, showToast: false);
        RefreshModePresentation();

        if (!string.IsNullOrWhiteSpace(_loadWarning))
        {
            ShowBalloon("配置已回退", _loadWarning);
        }
    }

    public void OpenSettings()
    {
        if (_isClosing)
        {
            return;
        }

        if (_settingsForm is null || _settingsForm.IsDisposed)
        {
            _settingsForm = new SettingsForm(
                _settings,
                _requiresExplicitSave,
                _requiresExplicitSave ? _loadWarning : null,
                _modeCoordinator,
                _startupRegistration,
                _applicationCatalog);
            _settingsForm.SettingsSaved += OnSettingsSaved;
            _settingsForm.ModeSwitchCompleted += OnModeSwitchCompleted;
            _settingsForm.FormClosed += (_, _) => _settingsForm = null;
        }

        if (!_settingsForm.Visible)
        {
            _settingsForm.Show();
        }

        if (_settingsForm.WindowState == FormWindowState.Minimized)
        {
            _settingsForm.WindowState = FormWindowState.Normal;
        }

        _settingsForm.BringToFront();
        _settingsForm.Activate();
    }

    protected override void ExitThreadCore()
    {
        Cleanup();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Cleanup();
        }

        base.Dispose(disposing);
    }

    private ContextMenuStrip BuildContextMenu(out ToolStripMenuItem modeMenuItem)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => OpenSettings());

        modeMenuItem = new ToolStripMenuItem();
        modeMenuItem.Enabled = false;
        menu.Items.Add(modeMenuItem);

        menu.Items.Add("切换到默认模式", null, (_, _) => SelectDefaultMode());
        menu.Items.Add("释放卡键", null, (_, _) => ReleaseStuckKeys());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => ExitThread());
        return menu;
    }

    private void TryStartRawInput()
    {
        try
        {
            _rawInputHost = new RawInputHost(new ShortcutPressStateMachine(_settings.LongPressThresholdMs));
            _rawInputHost.ShortcutActionTriggered += OnShortcutActionTriggered;
            _rawInputHost.KeyboardDeviceRemoved += OnKeyboardDeviceRemoved;
        }
        catch (Exception exception)
        {
            ShowBalloon("专用键监听不可用", exception.Message);
        }
    }

    private void OnShortcutActionTriggered(ShortcutActionResult action)
    {
        switch (action)
        {
            case ShortcutActionResult.OpenSettings:
                OpenSettings();
                break;
            case ShortcutActionResult.ExecuteShortPress:
                ExecuteShortPress();
                break;
        }
    }

    private void ExecuteShortPress() => _ = ExecuteShortPressAsync();

    private async Task ExecuteShortPressAsync()
    {
        try
        {
            var result = await _shortPressActionDispatcher.DispatchAsync(
                _settings.ShortPressAction,
                _settings.ApplicationLaunch,
                _modeCoordinator.CycleNextMode);

            if (result.ModeSwitch is not null)
            {
                ApplyModeResult(result.ModeSwitch, showToast: true);
                return;
            }

            if (result.ApplicationLaunch is { Succeeded: false } launchResult)
            {
                ShowBalloon("应用启动失败", launchResult.ErrorMessage ?? "无法启动所选应用。");
            }
        }
        catch (Exception exception)
        {
            ShowBalloon("应用启动失败", exception.Message);
        }
    }

    private void SelectDefaultMode()
    {
        var result = _modeCoordinator.SelectMode(ModeProfile.DefaultId);
        ApplyModeResult(result, showToast: true);
    }

    private void ReleaseStuckKeys()
    {
        var releaseResult = _remappingController.ForceReleaseAll();
        var defaultResult = _modeCoordinator.SelectMode(ModeProfile.DefaultId);
        ApplyModeResult(defaultResult, showToast: true);

        if (!releaseResult.Succeeded)
        {
            ShowBalloon("键位恢复警告", releaseResult.Message ?? "部分目标键可能未能释放。");
        }
    }

    private void OnKeyboardDeviceRemoved()
    {
        var releaseResult = _remappingController.ForceReleaseAll();
        var defaultResult = _modeCoordinator.SelectMode(ModeProfile.DefaultId);
        ApplyModeResult(defaultResult, showToast: true);
        if (!releaseResult.Succeeded)
        {
            ShowBalloon("键盘断开", releaseResult.Message ?? "已尝试释放映射目标键。");
        }
    }

    private void ApplyModeResult(ModeSwitchResult result, bool showToast)
    {
        if (result.Applied)
        {
            _settings = _settings with { ActiveModeId = result.ActiveMode.Id };
        }

        RefreshModePresentation();
        if (showToast)
        {
            _modeToast.ShowModeResult(result);
        }
        else if (!result.Persisted && !string.IsNullOrWhiteSpace(result.Warning))
        {
            ShowBalloon("模式状态", result.Warning);
        }
    }

    private void OnSettingsSaved(AppSettings settings, ModeSwitchResult result)
    {
        _settings = settings;
        _requiresExplicitSave = !result.Persisted;
        RefreshModePresentation();
    }

    private void OnModeSwitchCompleted(ModeSwitchResult result)
    {
        ApplyModeResult(result, showToast: true);
    }

    private void RefreshModePresentation()
    {
        var activeMode = _modeCoordinator.ActiveMode;
        var presentation = TrayModePresentation.FromMode(activeMode);
        _modeMenuItem.Text = $"当前模式：{activeMode.Name}";
        _notifyIcon.Icon = presentation.IsCustomMode ? _activeIcon : _inactiveIcon;
        _notifyIcon.Text = presentation.ToolTipText;
    }

    private static Icon LoadTrayIcon(string iconFileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", iconFileName);
        return new Icon(path);
    }

    private void ShowBalloon(string title, string message)
    {
        if (!_notifyIcon.Visible)
        {
            return;
        }

        _notifyIcon.BalloonTipTitle = title;
        _notifyIcon.BalloonTipText = message.Length > 240 ? message[..240] : message;
        _notifyIcon.ShowBalloonTip(3000);
    }

    private void Cleanup()
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        _rawInputHost?.Dispose();
        _remappingController.ForceReleaseAll();
        _keyboardHook.Dispose();
        _settingsForm?.Dispose();
        _modeToast.Dispose();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _activeIcon.Dispose();
        _inactiveIcon.Dispose();
        _contextMenu.Dispose();
    }
}
