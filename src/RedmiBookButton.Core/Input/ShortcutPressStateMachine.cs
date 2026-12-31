namespace RedmiBookButton.Core.Input;

public enum ShortcutActionResult
{
    None,
    ExecuteShortPress,
    OpenSettings
}

public sealed class ShortcutPressStateMachine
{
    private readonly long _longPressThresholdMilliseconds;
    private bool _isDown;
    private bool _longPressTriggered;
    private long _pressedAtMilliseconds;

    public ShortcutPressStateMachine(int longPressThresholdMilliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(longPressThresholdMilliseconds);
        _longPressThresholdMilliseconds = longPressThresholdMilliseconds;
    }

    public ShortcutActionResult OnKeyDown(long monotonicMilliseconds)
    {
        if (_isDown)
        {
            return ShortcutActionResult.None;
        }

        _isDown = true;
        _longPressTriggered = false;
        _pressedAtMilliseconds = monotonicMilliseconds;
        return ShortcutActionResult.None;
    }

    public ShortcutActionResult OnTimer(long monotonicMilliseconds)
    {
        if (!_isDown || _longPressTriggered || !HasReachedThreshold(monotonicMilliseconds))
        {
            return ShortcutActionResult.None;
        }

        _longPressTriggered = true;
        return ShortcutActionResult.OpenSettings;
    }

    public void Cancel() => Reset();

    public ShortcutActionResult OnKeyUp(long monotonicMilliseconds)
    {
        if (!_isDown)
        {
            return ShortcutActionResult.None;
        }

        var reachedThreshold = HasReachedThreshold(monotonicMilliseconds);
        var result = _longPressTriggered || reachedThreshold
            ? _longPressTriggered ? ShortcutActionResult.None : ShortcutActionResult.OpenSettings
            : ShortcutActionResult.ExecuteShortPress;

        Reset();
        return result;
    }

    private bool HasReachedThreshold(long monotonicMilliseconds) =>
        monotonicMilliseconds >= _pressedAtMilliseconds &&
        monotonicMilliseconds - _pressedAtMilliseconds >= _longPressThresholdMilliseconds;

    private void Reset()
    {
        _isDown = false;
        _longPressTriggered = false;
        _pressedAtMilliseconds = 0;
    }
}
