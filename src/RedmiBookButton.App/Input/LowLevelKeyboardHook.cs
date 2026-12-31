using System.ComponentModel;
using System.Runtime.InteropServices;
using RedmiBookButton.Core.Input;

namespace RedmiBookButton.App.Input;

public sealed class LowLevelKeyboardHook : IKeyboardHookControl, IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyDown = 0x0104;
    private const int WmSysKeyUp = 0x0105;
    private const uint LlkhfExtended = 0x01;
    private const uint LlkhfInjected = 0x10;
    private const ushort ShortcutVirtualKey = 0xFF;
    private const ushort ShortcutScanCode = 0x72;

    private readonly List<KeyStroke> _physicallyDown = [];
    private HookProcedure? _hookProcedure;
    private Func<KeyboardInputEvent, RemapProcessResult>? _processor;
    private IntPtr _hookHandle;
    private bool _disposed;

    public bool IsInstalled => _hookHandle != IntPtr.Zero;

    public void SetProcessor(Func<KeyboardInputEvent, RemapProcessResult> processor)
    {
        ArgumentNullException.ThrowIfNull(processor);
        if (IsInstalled)
        {
            throw new InvalidOperationException("必须在安装键盘钩子之前设置事件处理器。");
        }

        _processor = processor;
    }

    public void Install()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsInstalled)
        {
            return;
        }

        if (_processor is null)
        {
            throw new InvalidOperationException("尚未设置键盘事件处理器。");
        }

        _hookProcedure = HookCallback;
        _hookHandle = SetWindowsHookEx(WhKeyboardLl, _hookProcedure, GetModuleHandle(null), 0);
        if (_hookHandle == IntPtr.Zero)
        {
            _hookProcedure = null;
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法安装低级键盘钩子。");
        }
    }

    public void Uninstall()
    {
        if (!IsInstalled)
        {
            _physicallyDown.Clear();
            return;
        }

        if (!UnhookWindowsHookEx(_hookHandle))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法卸载低级键盘钩子。");
        }

        _hookHandle = IntPtr.Zero;
        _hookProcedure = null;
        _physicallyDown.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Uninstall();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private IntPtr HookCallback(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0)
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var message = unchecked((int)wParam.ToInt64());
        if (!TryGetTransition(message, out var transition))
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var nativeKey = Marshal.PtrToStructure<KeyboardLlHookStruct>(lParam);
        if (IsOwnInjectedInput(nativeKey))
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var key = new KeyStroke(
            checked((ushort)nativeKey.VirtualKey),
            checked((ushort)nativeKey.ScanCode),
            (nativeKey.Flags & LlkhfExtended) != 0);

        if (key.VirtualKey == ShortcutVirtualKey && key.ScanCode == ShortcutScanCode)
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }

        var isRepeat = transition == KeyTransition.Down && IsPhysicallyDown(key);
        TrackPhysicalKey(key, transition, isRepeat);

        try
        {
            var result = _processor?.Invoke(new KeyboardInputEvent(key, transition, isRepeat));
            return result?.SuppressOriginal == true
                ? new IntPtr(1)
                : CallNextHookEx(_hookHandle, code, wParam, lParam);
        }
        catch
        {
            return CallNextHookEx(_hookHandle, code, wParam, lParam);
        }
    }

    private bool IsPhysicallyDown(KeyStroke key) =>
        _physicallyDown.Any(held => held.MatchesSource(key));

    private void TrackPhysicalKey(KeyStroke key, KeyTransition transition, bool isRepeat)
    {
        if (transition == KeyTransition.Down)
        {
            if (!isRepeat)
            {
                _physicallyDown.Add(key);
            }

            return;
        }

        var index = _physicallyDown.FindIndex(held => held.MatchesSource(key));
        if (index >= 0)
        {
            _physicallyDown.RemoveAt(index);
        }
    }

    private static bool IsOwnInjectedInput(KeyboardLlHookStruct key) =>
        (key.Flags & LlkhfInjected) != 0 &&
        key.ExtraInformation.ToUInt64() == SendInputKeyboardSink.InjectionMarker.ToUInt64();

    private static bool TryGetTransition(int message, out KeyTransition transition)
    {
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
                transition = default;
                return false;
        }
    }

    private delegate IntPtr HookProcedure(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardLlHookStruct
    {
        public uint VirtualKey;
        public uint ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInformation;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookId, HookProcedure callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
