using System.Drawing;
using System.Windows.Forms;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.UI;

public sealed class ModeToastForm : Form
{
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private readonly Label _message;
    private readonly Font _messageFont;
    private readonly System.Windows.Forms.Timer _hideTimer;

    public ModeToastForm(int durationMilliseconds = 1200)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        Opacity = 0.88;
        BackColor = Color.FromArgb(28, 31, 38);
        ForeColor = Color.White;
        Size = new Size(340, 92);
        _messageFont = new Font(SystemFonts.MessageBoxFont?.FontFamily ?? FontFamily.GenericSansSerif, 12, FontStyle.Bold);

        _message = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = _messageFont,
            ForeColor = ForeColor,
            Padding = new Padding(12)
        };
        Controls.Add(_message);

        _hideTimer = new System.Windows.Forms.Timer { Interval = Math.Max(250, durationMilliseconds) };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            Hide();
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= WsExNoActivate | WsExToolWindow;
            return parameters;
        }
    }

    public void ShowModeResult(ModeSwitchResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (!result.Applied)
        {
            _message.Text = $"模式切换失败\n{result.Warning ?? "当前模式保持不变"}";
        }
        else if (!result.Persisted)
        {
            _message.Text = $"{result.ActiveMode.Name}\n当前会话已切换，未保存";
        }
        else
        {
            _message.Text = $"模式已切换\n{result.ActiveMode.Name}";
        }

        PositionAtBottomCenter();
        if (!Visible)
        {
            Show();
        }

        _hideTimer.Stop();
        _hideTimer.Start();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _hideTimer.Stop();
            _hideTimer.Dispose();
            _messageFont.Dispose();
        }

        base.Dispose(disposing);
    }

    private void PositionAtBottomCenter()
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? Screen.GetWorkingArea(this);
        Location = new Point(
            area.Left + (area.Width - Width) / 2,
            area.Bottom - Height - 96);
    }
}
