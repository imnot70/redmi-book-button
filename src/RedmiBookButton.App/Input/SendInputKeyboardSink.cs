using System.Runtime.InteropServices;
using RedmiBookButton.Core.Input;

namespace RedmiBookButton.App.Input;

public sealed class SendInputKeyboardSink : IKeyboardOutputSink
{
    private const uint InputKeyboard = 1;
    private const uint KeyeventfExtendedKey = 0x0001;
    private const uint KeyeventfKeyUp = 0x0002;
    private const uint KeyeventfScanCode = 0x0008;

    internal static readonly UIntPtr InjectionMarker = new(0x52424B54u);

    public bool TrySendBatch(IReadOnlyList<KeyboardOutputEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);
        if (events.Count == 0)
        {
            return true;
        }

        var inputs = events.Select(CreateInput).ToArray();
        var inserted = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        return inserted == inputs.Length;
    }

    private static Input CreateInput(KeyboardOutputEvent keyboardEvent)
    {
        var key = keyboardEvent.Key;
        var flags = keyboardEvent.Transition == KeyTransition.Up ? KeyeventfKeyUp : 0u;
        ushort virtualKey;
        ushort scanCode;

        if (key.ScanCode != 0)
        {
            virtualKey = 0;
            scanCode = key.ScanCode;
            flags |= KeyeventfScanCode;
            if (key.IsExtended)
            {
                flags |= KeyeventfExtendedKey;
            }
        }
        else
        {
            virtualKey = key.VirtualKey;
            scanCode = 0;
            if (key.IsExtended)
            {
                flags |= KeyeventfExtendedKey;
            }
        }

        return new Input
        {
            Type = InputKeyboard,
            Data = new InputUnion
            {
                Keyboard = new KeyboardInput
                {
                    VirtualKey = virtualKey,
                    ScanCode = scanCode,
                    Flags = flags,
                    Time = 0,
                    ExtraInformation = InjectionMarker
                }
            }
        };
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint inputCount, Input[] inputs, int inputSize);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MouseInput Mouse;

        [FieldOffset(0)]
        public KeyboardInput Keyboard;

        [FieldOffset(0)]
        public HardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HardwareInput
    {
        public uint Message;
        public ushort ParameterLow;
        public ushort ParameterHigh;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInformation;
    }
}
