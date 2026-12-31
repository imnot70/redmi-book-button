namespace RedmiBookButton.Core.Input;

public readonly record struct KeyStroke(ushort VirtualKey, ushort ScanCode, bool IsExtended)
{
    public bool MatchesSource(KeyStroke input)
    {
        if (ScanCode != 0 && input.ScanCode != 0)
        {
            return ScanCode == input.ScanCode && IsExtended == input.IsExtended;
        }

        return VirtualKey == input.VirtualKey;
    }
}

public sealed record KeyMapping(KeyStroke From, KeyStroke To);
