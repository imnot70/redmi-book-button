using RedmiBookButton.App.Input;
using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.App.Tests.Input;

public sealed class RawInputHostTests
{
    [Fact]
    public void TranslatesSpecialKeyDown()
    {
        var matched = RawInputHost.TryTranslateSpecialKey(0xFF, 0x72, 0x0100, out var transition);

        Assert.True(matched);
        Assert.Equal(KeyTransition.Down, transition);
    }

    [Fact]
    public void TranslatesSpecialKeyUp()
    {
        var matched = RawInputHost.TryTranslateSpecialKey(0xFF, 0x72, 0x0101, out var transition);

        Assert.True(matched);
        Assert.Equal(KeyTransition.Up, transition);
    }

    [Fact]
    public void IgnoresOtherVirtualKey()
    {
        Assert.False(RawInputHost.TryTranslateSpecialKey(0x41, 0x72, 0x0100, out _));
    }

    [Fact]
    public void IgnoresOtherScanCode()
    {
        Assert.False(RawInputHost.TryTranslateSpecialKey(0xFF, 0x71, 0x0100, out _));
    }

    [Fact]
    public void IgnoresUnknownMessage()
    {
        Assert.False(RawInputHost.TryTranslateSpecialKey(0xFF, 0x72, 0x0200, out _));
    }
}
