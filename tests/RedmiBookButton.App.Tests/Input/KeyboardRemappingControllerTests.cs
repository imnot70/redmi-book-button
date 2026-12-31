using RedmiBookButton.App.Input;
using RedmiBookButton.Core.Input;
using Xunit;

namespace RedmiBookButton.App.Tests.Input;

public sealed class KeyboardRemappingControllerTests
{
    [Fact]
    public void DisableWithHeldKeyDrainsOldTargetOnSourceUp()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink();
        var controller = CreateController(hook, sink);

        Assert.True(controller.Enable(new[] { new KeyMapping(source, target) }).Succeeded);
        Assert.True(controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false)).SuppressOriginal);
        Assert.True(controller.Disable().Succeeded);
        Assert.True(hook.IsInstalled);

        var keyUp = controller.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));

        Assert.True(keyUp.SuppressOriginal);
        Assert.Equal(new KeyboardOutputEvent(target, KeyTransition.Up), Assert.Single(sink.SentEvents[^1]));
        Assert.False(hook.IsInstalled);
    }

    [Fact]
    public void DrainModePassesNewKeyDown()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var unrelated = new KeyStroke(0x41, 0x1E, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink();
        var controller = CreateController(hook, sink);

        controller.Enable(new[] { new KeyMapping(source, target) });
        controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));
        controller.Disable();

        var passThrough = controller.Process(new KeyboardInputEvent(unrelated, KeyTransition.Down, false));

        Assert.False(passThrough.SuppressOriginal);
        Assert.Single(sink.SentEvents);
        Assert.True(hook.IsInstalled);
    }

    [Fact]
    public void SendInputDownFailurePassesSourceAndDisables()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink(false, true);
        var controller = CreateController(hook, sink);
        controller.Enable(new[] { new KeyMapping(source, target) });

        var result = controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        Assert.False(result.SuppressOriginal);
        Assert.NotNull(result.Warning);
        Assert.False(hook.IsInstalled);
        Assert.Equal(2, sink.Batches.Count);
        Assert.Equal(new KeyboardOutputEvent(target, KeyTransition.Up), Assert.Single(sink.Batches[1]));
    }

    [Fact]
    public void SendInputUpFailureAttemptsReleaseAndDisables()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink(true, false, true);
        var controller = CreateController(hook, sink);
        controller.Enable(new[] { new KeyMapping(source, target) });
        controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        var result = controller.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));

        Assert.True(result.SuppressOriginal);
        Assert.NotNull(result.Warning);
        Assert.False(hook.IsInstalled);
        Assert.Equal(3, sink.Batches.Count);
        Assert.Equal(new KeyboardOutputEvent(target, KeyTransition.Up), Assert.Single(sink.Batches[2]));
    }

    [Fact]
    public void DrainUninstallFailureIsReported()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink();
        var controller = CreateController(hook, sink);
        controller.Enable(new[] { new KeyMapping(source, target) });
        controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));
        controller.Disable();
        hook.FailUninstall = true;

        var result = controller.Process(new KeyboardInputEvent(source, KeyTransition.Up, false));

        Assert.True(result.SuppressOriginal);
        Assert.NotNull(result.Warning);
        Assert.True(hook.IsInstalled);
    }

    [Fact]
    public void ForceReleaseAllEmitsTargetUpAndUnhooks()
    {
        var source = new KeyStroke(0x14, 0x3A, false);
        var target = new KeyStroke(0xA2, 0x1D, false);
        var hook = new FakeHookControl();
        var sink = new FakeOutputSink();
        var controller = CreateController(hook, sink);
        controller.Enable(new[] { new KeyMapping(source, target) });
        controller.Process(new KeyboardInputEvent(source, KeyTransition.Down, false));

        var result = controller.ForceReleaseAll();

        Assert.True(result.Succeeded);
        Assert.False(hook.IsInstalled);
        Assert.Equal(new KeyboardOutputEvent(target, KeyTransition.Up), Assert.Single(sink.SentEvents[^1]));
    }

    private static KeyboardRemappingController CreateController(FakeHookControl hook, FakeOutputSink sink) =>
        new(new KeyboardMappingEngine(), hook, sink);

    private sealed class FakeHookControl : IKeyboardHookControl
    {
        public bool IsInstalled { get; private set; }
        public bool FailUninstall { get; set; }

        public void Install() => IsInstalled = true;

        public void Uninstall()
        {
            if (FailUninstall)
            {
                throw new InvalidOperationException("unhook failed");
            }

            IsInstalled = false;
        }
    }

    private sealed class FakeOutputSink(params bool[] results) : IKeyboardOutputSink
    {
        private readonly Queue<bool> _results = new(results);

        public List<IReadOnlyList<KeyboardOutputEvent>> Batches { get; } = [];

        public List<IReadOnlyList<KeyboardOutputEvent>> SentEvents =>
            Batches.Where((_, index) => _sentResults[index]).ToList();

        private readonly List<bool> _sentResults = [];

        public bool TrySendBatch(IReadOnlyList<KeyboardOutputEvent> events)
        {
            var copy = events.ToArray();
            Batches.Add(copy);
            var succeeded = _results.Count == 0 || _results.Dequeue();
            _sentResults.Add(succeeded);
            return succeeded;
        }
    }
}
