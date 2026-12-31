using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.Core.Tests.Input;

public sealed class KeyStrokeTests
{
    [Fact]
    public void MatchesPhysicalScanAndExtendedFlag()
    {
        var configured = new KeyStroke(0x41, 0x1E, false);

        Assert.True(configured.MatchesSource(new KeyStroke(0x51, 0x1E, false)));
        Assert.False(configured.MatchesSource(new KeyStroke(0x41, 0x1E, true)));
    }

    [Fact]
    public void FallsBackToVirtualKeyWhenScanUnavailable()
    {
        var configured = new KeyStroke(0x14, 0, false);

        Assert.True(configured.MatchesSource(new KeyStroke(0x14, 0x3A, false)));
        Assert.False(configured.MatchesSource(new KeyStroke(0xA2, 0x1D, false)));
    }
}
