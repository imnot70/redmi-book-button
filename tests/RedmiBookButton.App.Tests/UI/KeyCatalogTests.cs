using RedmiBookButton.App.UI;
using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.App.Tests.UI;

public sealed class KeyCatalogTests
{
    [Fact]
    public void FindsSavedLeftAltAndLeftCtrlKeys()
    {
        var leftAlt = KeyCatalog.Find(new KeyStroke(0xA4, 0x38, false));
        var leftCtrl = KeyCatalog.Find(new KeyStroke(0xA2, 0x1D, false));

        Assert.Equal("Left Alt", leftAlt?.Name);
        Assert.Equal("Left Ctrl", leftCtrl?.Name);
    }

    [Fact]
    public void ContainsRequiredKeysAndDistinctModifiers()
    {
        var keys = KeyCatalog.GetAll();

        Assert.Contains(keys, key => key.Name == "Caps Lock");
        Assert.Contains(keys, key => key.Name == "A");
        Assert.Contains(keys, key => key.Name == "F1");
        Assert.Contains(keys, key => key.Name == "Left Ctrl");
        Assert.Contains(keys, key => key.Name == "Right Ctrl");
        Assert.Contains(keys, key => key.Name.Contains("Numpad 0", StringComparison.Ordinal));

        var leftCtrl = Assert.Single(keys, key => key.Name == "Left Ctrl");
        var rightCtrl = Assert.Single(keys, key => key.Name == "Right Ctrl");
        Assert.NotEqual(leftCtrl.Key, rightCtrl.Key);
    }

    [Fact]
    public void UsesScanAndExtendedIdentity()
    {
        var keys = KeyCatalog.GetAll();
        var leftCtrl = Assert.Single(keys, key => key.Name == "Left Ctrl").Key;
        var rightCtrl = Assert.Single(keys, key => key.Name == "Right Ctrl").Key;

        Assert.Equal(leftCtrl.ScanCode, rightCtrl.ScanCode);
        Assert.NotEqual(leftCtrl.IsExtended, rightCtrl.IsExtended);
    }
}
