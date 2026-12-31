using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RedmiBookButton.Core.Input;

namespace RedmiBookButton.App.Input;

public sealed class RawInputHost : NativeWindow, IDisposable
{
    private const int WmInput = 0x00FF;
    private const int WmInputDeviceChange = 0x00FE;
    private const uint WmKeyDown = 0x0100;
    private const uint WmKeyUp = 0x0101;
    private const uint WmSysKeyDown = 0x0104;
    private const uint WmSysKeyUp = 0x0105;
    private const uint RidInput = 0x10000003;
    private const uint RidevInputSink = 0x00000100;
    private const uint RidevRemove = 0x00000001;
    private const uint RidevDevNotify = 0x00002000;
    private const uint RimTypeKeyboard = 1;
    private const int GidcRemoval = 2;
    private const ushort GenericDesktopUsagePage = 0x01;
    private const ushort KeyboardUsage = 0x06;
    private const ushort ShortcutVirtualKey = 0xFF;
    private const ushort ShortcutScanCode = 0x72;

    private readonly ShortcutPressStateMachine _stateMachine;
    private readonly System.Windows.Forms.Timer _pressTimer;
    private readonly Stopwatch _stopwatch = Stopwatch.StartNew();
    private bool _shortcutKeyDown;
    private bool _registered;
    private bool _disposed;

    public RawInputHost(ShortcutPressStateMachine stateMachine)
    {
        _stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));
        _pressTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _pressTimer.Tick += OnPressTimerTick;

        CreateHandle(new CreateParams { Caption = "RedmiBookButton.RawInputHost" });
        try
        {
            RegisterKeyboardInput();
            _registered = true;
        }
        catch
        {
            DestroyHandle();
            _pressTimer.Dispose();
            throw;
        }
    }

    public event Action<ShortcutActionResult>? ShortcutActionTriggered;

    public event Action? KeyboardDeviceRemoved;

    public static bool TryTranslateSpecialKey(
        ushort virtualKey,
        ushort scanCode,
        uint message,
        out KeyTransition transition)
    {
        transition = default;
        if (virtualKey != ShortcutVirtualKey || scanCode != ShortcutScanCode)
        {
            return false;
        }

        switch (message)
        {
            case WmKeyDown:
            case WmSysKeyDown:
                transition = KeyTransition.Down;
                return true;
            case WmKeyUp:
            case WmSysKeyUp:
                transition = KeyTransition.Up;
                return true;
            default:
                return false;
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmInput)
        {
            ProcessRawInput(message.LParam);
        }
        else if (message.Msg == WmInputDeviceChange && message.WParam.ToInt32() == GidcRemoval)
        {
            _pressTimer.Stop();
            _shortcutKeyDown = false;
            _stateMachine.Cancel();
            KeyboardDeviceRemoved?.Invoke();
        }

        base.WndProc(ref message);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _pressTimer.Stop();
        _pressTimer.Tick -= OnPressTimerTick;
        _pressTimer.Dispose();
        _stateMachine.Cancel();
        _shortcutKeyDown = false;

        if (_registered)
        {
            UnregisterKeyboardInput();
            _registered = false;
        }

        DestroyHandle();
        GC.SuppressFinalize(this);
    }

    private void RegisterKeyboardInput()
    {
        var device = new RawInputDevice
        {
            UsagePage = GenericDesktopUsagePage,
            Usage = KeyboardUsage,
            Flags = RidevInputSink | RidevDevNotify,
            Target = Handle
        };

        if (!RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RawInputDevice>()))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法注册键盘 Raw Input。");
        }
    }

    private void UnregisterKeyboardInput()
    {
        var device = new RawInputDevice
        {
            UsagePage = GenericDesktopUsagePage,
            Usage = KeyboardUsage,
            Flags = RidevRemove,
            Target = IntPtr.Zero
        };

        RegisterRawInputDevices(new[] { device }, 1, (uint)Marshal.SizeOf<RawInputDevice>());
    }

    private void ProcessRawInput(IntPtr rawInput)
    {
        var headerSize = (uint)Marshal.SizeOf<RawInputHeader>();
        uint size = 0;
        var result = GetRawInputData(rawInput, RidInput, IntPtr.Zero, ref size, headerSize);
        if (result == uint.MaxValue || size < headerSize || size > 65536)
        {
            return;
        }

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            var read = GetRawInputData(rawInput, RidInput, buffer, ref size, headerSize);
            if (read == uint.MaxValue || read < headerSize)
            {
                return;
            }

            var header = Marshal.PtrToStructure<RawInputHeader>(buffer);
            if (header.Type != RimTypeKeyboard)
            {
                return;
            }

            var keyboard = Marshal.PtrToStructure<RawKeyboard>(IntPtr.Add(buffer, (int)headerSize));
            if (!TryTranslateSpecialKey(keyboard.VirtualKey, keyboard.MakeCode, keyboard.Message, out var transition))
            {
                return;
            }

            var now = _stopwatch.ElapsedMilliseconds;
            if (transition == KeyTransition.Down)
            {
                if (_shortcutKeyDown)
                {
                    _stateMachine.OnKeyDown(now);
                    return;
                }

                _shortcutKeyDown = true;
                _stateMachine.OnKeyDown(now);
                _pressTimer.Start();
                return;
            }

            if (!_shortcutKeyDown)
            {
                _stateMachine.OnKeyUp(now);
                return;
            }

            _shortcutKeyDown = false;
            _pressTimer.Stop();
            RaiseAction(_stateMachine.OnKeyUp(now));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private void OnPressTimerTick(object? sender, EventArgs e)
    {
        var action = _stateMachine.OnTimer(_stopwatch.ElapsedMilliseconds);
        if (action == ShortcutActionResult.OpenSettings)
        {
            _pressTimer.Stop();
        }

        RaiseAction(action);
    }

    private void RaiseAction(ShortcutActionResult action)
    {
        if (action != ShortcutActionResult.None)
        {
            ShortcutActionTriggered?.Invoke(action);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputHeader
    {
        public uint Type;
        public uint Size;
        public IntPtr Device;
        public IntPtr WParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawKeyboard
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VirtualKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint deviceCount, uint structureSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(IntPtr rawInput, uint command, IntPtr data, ref uint size, uint headerSize);
}
