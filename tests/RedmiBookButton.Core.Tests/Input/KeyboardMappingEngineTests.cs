using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.Core.Tests.Input;

public sealed class KeyboardMappingEngineTests
{
    [Fact]
    public void MapsDownAndUpAsAPair()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var engine = CreateEngine(new KeyMapping(source, target));

        var down = engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));
        var up = engine.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));

        Assert.True(down.SuppressOriginal);
        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Down) }, down.Outputs);
        Assert.True(up.SuppressOriginal);
        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Up) }, up.Outputs);
    }

    [Fact]
    public void TwoWaySwapUsesPhysicalSourceOnly()
    {
        var capsLock = new KeyStroke(0x14, 0x3A, false);
        var leftCtrl = new KeyStroke(0xA2, 0x1D, false);
        var engine = CreateEngine(
            new KeyMapping(capsLock, leftCtrl),
            new KeyMapping(leftCtrl, capsLock));

        var capsResult = engine.Process(new KeyboardInputEvent(capsLock, KeyTransition.Down, false));
        var ctrlResult = engine.Process(new KeyboardInputEvent(leftCtrl, KeyTransition.Down, false));

        Assert.Equal(new[] { new KeyboardOutputEvent(leftCtrl, KeyTransition.Down) }, capsResult.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(capsLock, KeyTransition.Down) }, ctrlResult.Outputs);
    }

    [Fact]
    public void LeftAndRightModifiersAreDistinct()
    {
        var leftCtrl = new KeyStroke(0xA2, 0x1D, false);
        var rightCtrl = new KeyStroke(0xA3, 0x1D, true);
        var keyA = new KeyStroke(0x41, 0x1E, false);
        var keyB = new KeyStroke(0x42, 0x30, false);
        var engine = CreateEngine(new KeyMapping(leftCtrl, keyA), new KeyMapping(rightCtrl, keyB));

        var leftResult = engine.Process(new KeyboardInputEvent(leftCtrl, KeyTransition.Down, false));
        var rightResult = engine.Process(new KeyboardInputEvent(rightCtrl, KeyTransition.Down, false));

        Assert.Equal(new[] { new KeyboardOutputEvent(keyA, KeyTransition.Down) }, leftResult.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(keyB, KeyTransition.Down) }, rightResult.Outputs);
    }

    [Fact]
    public void CapsLockAsModifierSuppressesOriginalToggleKey()
    {
        var capsLock = new KeyStroke(0x14, 0x3A, false);
        var leftCtrl = new KeyStroke(0xA2, 0x1D, false);
        var engine = CreateEngine(new KeyMapping(capsLock, leftCtrl));

        var down = engine.Process(new KeyboardInputEvent(capsLock, KeyTransition.Down, false));
        var up = engine.Process(new KeyboardInputEvent(capsLock, KeyTransition.Up, false));

        Assert.True(down.SuppressOriginal);
        Assert.True(up.SuppressOriginal);
        Assert.Equal(new[] { new KeyboardOutputEvent(leftCtrl, KeyTransition.Down) }, down.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(leftCtrl, KeyTransition.Up) }, up.Outputs);
    }

    [Fact]
    public void RepeatDownRepeatsTargetDown()
    {
        var source = new KeyStroke(0x41, 0x1E, false);
        var target = new KeyStroke(0x42, 0x30, false);
        var engine = CreateEngine(new KeyMapping(source, target));

        var firstDown = engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));
        var repeatedDown = engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, true));

        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Down) }, firstDown.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Down) }, repeatedDown.Outputs);
    }

    [Fact]
    public void ProfileChangeWhileHeldReleasesOriginalTarget()
    {
        var source = new KeyStroke(0x41, 0x1E, false);
        var originalTarget = new KeyStroke(0x42, 0x30, false);
        var nextTarget = new KeyStroke(0x43, 0x2E, false);
        var engine = CreateEngine(new KeyMapping(source, originalTarget));
        engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        engine.ReplaceMappings(new[] { new KeyMapping(source, nextTarget) });
        var oldKeyUp = engine.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));
        var nextKeyDown = engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        Assert.Equal(new[] { new KeyboardOutputEvent(originalTarget, KeyTransition.Up) }, oldKeyUp.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(nextTarget, KeyTransition.Down) }, nextKeyDown.Outputs);
    }

    [Fact]
    public void SharedTargetStaysDownUntilAllSourcesRelease()
    {
        var sourceA = new KeyStroke(0x41, 0x1E, false);
        var sourceB = new KeyStroke(0x42, 0x30, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var engine = CreateEngine(new KeyMapping(sourceA, target), new KeyMapping(sourceB, target));

        var firstDown = engine.Process(new KeyboardInputEvent(sourceA, KeyTransition.Down, false));
        var secondDown = engine.Process(new KeyboardInputEvent(sourceB, KeyTransition.Down, false));
        var firstUp = engine.Process(new KeyboardInputEvent(sourceA, KeyTransition.Up, false));
        var secondUp = engine.Process(new KeyboardInputEvent(sourceB, KeyTransition.Up, false));

        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Down) }, firstDown.Outputs);
        Assert.Empty(secondDown.Outputs);
        Assert.Empty(firstUp.Outputs);
        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Up) }, secondUp.Outputs);
    }

    [Fact]
    public void UnmappedKeyPassesThrough()
    {
        var engine = CreateEngine();
        var input = new KeyboardInputEvent(new KeyStroke(0x41, 0x1E, false), KeyTransition.Down, false);

        var result = engine.Process(input);

        Assert.False(result.SuppressOriginal);
        Assert.Empty(result.Outputs);
    }

    [Fact]
    public void HasPendingKeysTracksHeldSourceAcrossMappingChange()
    {
        var source = new KeyStroke(0x41, 0x1E, false);
        var target = new KeyStroke(0x42, 0x30, false);
        var engine = CreateEngine(new KeyMapping(source, target));

        Assert.False(engine.HasPendingKeys);
        engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));
        Assert.True(engine.HasPendingKeys);

        engine.ReplaceMappings(Array.Empty<KeyMapping>());
        Assert.True(engine.HasPendingKeys);

        engine.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));
        Assert.False(engine.HasPendingKeys);
    }

    [Fact]
    public void ReleaseAllEmitsOutstandingKeyUps()
    {
        var source = new KeyStroke(0x41, 0x1E, false);
        var target = new KeyStroke(0x42, 0x30, false);
        var engine = CreateEngine(new KeyMapping(source, target));
        engine.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        var released = engine.ReleaseAll();
        var sourceUpAfterRelease = engine.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));

        Assert.Equal(new[] { new KeyboardOutputEvent(target, KeyTransition.Up) }, released);
        Assert.False(sourceUpAfterRelease.SuppressOriginal);
    }

    private static KeyboardMappingEngine CreateEngine(params KeyMapping[] mappings)
    {
        var engine = new KeyboardMappingEngine();
        engine.ReplaceMappings(mappings);
        return engine;
    }
}
