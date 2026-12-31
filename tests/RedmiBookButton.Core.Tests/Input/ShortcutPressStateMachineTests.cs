using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.Core.Tests.Input;

public sealed class ShortcutPressStateMachineTests
{
    [Fact]
    public void KeyUpBefore800MsExecutesShortPress()
    {
        var stateMachine = new ShortcutPressStateMachine(800);

        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyDown(0));
        Assert.Equal(ShortcutActionResult.ExecuteShortPress, stateMachine.OnKeyUp(799));
    }

    [Fact]
    public void KeyUpAt800MsIsLongPressEvenIfTimerDelayed()
    {
        var stateMachine = new ShortcutPressStateMachine(800);

        stateMachine.OnKeyDown(0);

        Assert.Equal(ShortcutActionResult.OpenSettings, stateMachine.OnKeyUp(800));
    }

    [Fact]
    public void TimerAt800MsOpensSettingsOnce()
    {
        var stateMachine = new ShortcutPressStateMachine(800);
        stateMachine.OnKeyDown(0);

        Assert.Equal(ShortcutActionResult.OpenSettings, stateMachine.OnTimer(800));
        Assert.Equal(ShortcutActionResult.None, stateMachine.OnTimer(900));
        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyUp(1000));
    }

    [Fact]
    public void LongPressReleaseDoesNotExecuteShortPress()
    {
        var stateMachine = new ShortcutPressStateMachine(800);
        stateMachine.OnKeyDown(100);

        Assert.Equal(ShortcutActionResult.OpenSettings, stateMachine.OnTimer(900));
        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyUp(1000));
    }

    [Fact]
    public void RepeatedDownDoesNotResetStartTime()
    {
        var stateMachine = new ShortcutPressStateMachine(800);
        stateMachine.OnKeyDown(0);

        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyDown(500));
        Assert.Equal(ShortcutActionResult.OpenSettings, stateMachine.OnTimer(800));
    }

    [Fact]
    public void CancelResetsIncompletePressWithoutAction()
    {
        var stateMachine = new ShortcutPressStateMachine(800);
        stateMachine.OnKeyDown(0);

        stateMachine.Cancel();

        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyUp(1000));
        stateMachine.OnKeyDown(2000);
        Assert.Equal(ShortcutActionResult.ExecuteShortPress, stateMachine.OnKeyUp(2500));
    }

    [Fact]
    public void UnmatchedKeyUpDoesNothing()
    {
        var stateMachine = new ShortcutPressStateMachine(800);

        Assert.Equal(ShortcutActionResult.None, stateMachine.OnKeyUp(100));
    }
}
