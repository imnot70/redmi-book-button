using RedmiBookButton.Core.Input;
using RedmiBookButton.Core.Modes;

namespace RedmiBookButton.App.Input;

public interface IKeyboardHookControl
{
    bool IsInstalled { get; }
    void Install();
    void Uninstall();
}

public interface IKeyboardOutputSink
{
    bool TrySendBatch(IReadOnlyList<KeyboardOutputEvent> events);
}

public sealed record RemapProcessResult(bool SuppressOriginal, string? Warning);

public sealed class KeyboardRemappingController : IKeyboardRemappingController
{
    private readonly KeyboardMappingEngine _engine;
    private readonly IKeyboardHookControl _hook;
    private readonly IKeyboardOutputSink _output;
    private ControllerState _state;

    public KeyboardRemappingController(
        KeyboardMappingEngine engine,
        IKeyboardHookControl hook,
        IKeyboardOutputSink output)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _hook = hook ?? throw new ArgumentNullException(nameof(hook));
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    public ModeFeatureResult Enable(IReadOnlyList<KeyMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);
        if (mappings.Count == 0)
        {
            return Disable();
        }

        try
        {
            _engine.ReplaceMappings(mappings);
            if (!_hook.IsInstalled)
            {
                _hook.Install();
            }

            _state = ControllerState.Active;
            return new ModeFeatureResult(true, null);
        }
        catch (Exception exception)
        {
            ForceReleaseAll();
            return new ModeFeatureResult(false, $"无法启用键位映射：{exception.Message}");
        }
    }

    public ModeFeatureResult Disable()
    {
        _engine.ReplaceMappings(Array.Empty<KeyMapping>());
        if (_engine.HasPendingKeys)
        {
            _state = ControllerState.Draining;
            return new ModeFeatureResult(true, null);
        }

        var warning = TryUninstallHook();
        _state = ControllerState.Disabled;
        return new ModeFeatureResult(warning is null, warning);
    }

    public ModeFeatureResult ForceReleaseAll()
    {
        var outputs = _engine.ReleaseAll();
        var sent = outputs.Count == 0 || TrySend(outputs);
        var warning = TryUninstallHook();
        _engine.ReplaceMappings(Array.Empty<KeyMapping>());
        _state = ControllerState.Disabled;

        if (!sent)
        {
            warning = CombineWarnings(warning, "无法可靠发送所有目标键的松开事件。");
        }

        return new ModeFeatureResult(warning is null, warning);
    }

    public RemapProcessResult Process(KeyboardInputEvent input)
    {
        if (_state == ControllerState.Disabled)
        {
            return new RemapProcessResult(false, null);
        }

        if (_state == ControllerState.Draining && input.Transition == KeyTransition.Down)
        {
            return new RemapProcessResult(false, null);
        }

        var decision = _engine.Process(input);
        if (!decision.SuppressOriginal || decision.Outputs.Count == 0)
        {
            var warning = FinishDrainIfEmpty();
            return new RemapProcessResult(decision.SuppressOriginal, warning);
        }

        if (TrySend(decision.Outputs))
        {
            var warning = FinishDrainIfEmpty();
            return new RemapProcessResult(decision.SuppressOriginal, warning);
        }

        return HandleOutputFailure(input, decision);
    }

    private RemapProcessResult HandleOutputFailure(KeyboardInputEvent input, RemapDecision decision)
    {
        var warning = "SendInput 未能完整发送目标键；键位映射已停用。";
        var retrySucceeded = false;

        if (input.Transition == KeyTransition.Up)
        {
            retrySucceeded = TrySend(decision.Outputs);
        }

        var outstanding = _engine.ReleaseAll();
        if (outstanding.Count != 0 && !TrySend(outstanding))
        {
            warning += " 部分待释放目标键也未能发送。";
        }

        warning = CombineWarnings(warning, TryUninstallHook());
        _engine.ReplaceMappings(Array.Empty<KeyMapping>());
        _state = ControllerState.Disabled;

        if (input.Transition == KeyTransition.Up && retrySucceeded)
        {
            warning = "SendInput 首次发送失败，重试成功；键位映射已停用。";
        }

        var suppressOriginal = input.Transition == KeyTransition.Down && !input.IsRepeat
            ? false
            : decision.SuppressOriginal;
        return new RemapProcessResult(suppressOriginal, warning);
    }

    private string? FinishDrainIfEmpty()
    {
        if (_state != ControllerState.Draining || _engine.HasPendingKeys)
        {
            return null;
        }

        var warning = TryUninstallHook();
        _state = ControllerState.Disabled;
        return warning;
    }

    private bool TrySend(IReadOnlyList<KeyboardOutputEvent> events)
    {
        if (events.Count == 0)
        {
            return true;
        }

        try
        {
            return _output.TrySendBatch(events);
        }
        catch
        {
            return false;
        }
    }

    private string? TryUninstallHook()
    {
        if (!_hook.IsInstalled)
        {
            return null;
        }

        try
        {
            _hook.Uninstall();
            return null;
        }
        catch (Exception exception)
        {
            return $"无法卸载键盘钩子：{exception.Message}";
        }
    }

    private static string? CombineWarnings(string? first, string? second)
    {
        if (string.IsNullOrWhiteSpace(first))
        {
            return second;
        }

        if (string.IsNullOrWhiteSpace(second))
        {
            return first;
        }

        return $"{first} {second}";
    }

    private enum ControllerState
    {
        Disabled,
        Active,
        Draining
    }
}
