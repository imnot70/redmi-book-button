using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;
using Xunit;

namespace RedmiBookButton.Core.Tests.Modes;

public sealed class KeyboardMappingFeatureHandlerTests
{
    [Fact]
    public void EmptyMappingsDisableController()
    {
        var controller = new FakeController();
        var handler = new KeyboardMappingFeatureHandler(controller);
        var mode = CreateMode(Array.Empty<KeyMapping>());

        var result = handler.Apply(mode);

        Assert.True(result.Succeeded);
        Assert.Equal(1, controller.DisableCalls);
        Assert.Empty(controller.EnabledMappings);
    }

    [Fact]
    public void ActiveMappingsEnableController()
    {
        var mapping = new KeyMapping(new KeyStroke(0x14, 0x3A, false), new KeyStroke(0xA2, 0x1D, false));
        var controller = new FakeController();
        var handler = new KeyboardMappingFeatureHandler(controller);

        var result = handler.Apply(CreateMode(new[] { mapping }));

        Assert.True(result.Succeeded);
        Assert.Equal(new[] { mapping }, controller.EnabledMappings);
        Assert.Equal(0, controller.DisableCalls);
    }

    [Fact]
    public void ControllerFailureReturnsFailedResult()
    {
        var controller = new FakeController { Result = new ModeFeatureResult(false, "hook failed") };
        var handler = new KeyboardMappingFeatureHandler(controller);
        var mapping = new KeyMapping(new KeyStroke(0x14, 0x3A, false), new KeyStroke(0xA2, 0x1D, false));

        var result = handler.Apply(CreateMode(new[] { mapping }));

        Assert.False(result.Succeeded);
        Assert.Equal("hook failed", result.Message);
    }

    private static ModeProfile CreateMode(IReadOnlyList<KeyMapping> mappings) =>
        new("coding", "Coding", new ModeFeatureSettings(new KeyboardMappingSettings(mappings)));

    private sealed class FakeController : IKeyboardRemappingController
    {
        public ModeFeatureResult Result { get; set; } = new(true, null);
        public IReadOnlyList<KeyMapping> EnabledMappings { get; private set; } = Array.Empty<KeyMapping>();
        public int DisableCalls { get; private set; }

        public ModeFeatureResult Enable(IReadOnlyList<KeyMapping> mappings)
        {
            EnabledMappings = mappings;
            return Result;
        }

        public ModeFeatureResult Disable()
        {
            DisableCalls++;
            return Result;
        }
    }
}
