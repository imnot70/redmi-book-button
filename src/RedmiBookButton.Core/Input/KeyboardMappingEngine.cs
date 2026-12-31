namespace RedmiBookButton.Core.Input;

public enum KeyTransition
{
    Down,
    Up
}

public sealed record KeyboardInputEvent(KeyStroke Key, KeyTransition Transition, bool IsRepeat);

public sealed record KeyboardOutputEvent(KeyStroke Key, KeyTransition Transition);

public sealed record RemapDecision(bool SuppressOriginal, IReadOnlyList<KeyboardOutputEvent> Outputs);

public sealed class KeyboardMappingEngine
{
    private IReadOnlyList<KeyMapping> _mappings = Array.Empty<KeyMapping>();
    private readonly List<HeldSource> _heldSources = [];
    private readonly List<HeldTarget> _heldTargets = [];

    public bool HasPendingKeys => _heldSources.Count != 0;

    public RemapDecision Process(KeyboardInputEvent input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return input.Transition switch
        {
            KeyTransition.Down => ProcessDown(input),
            KeyTransition.Up => ProcessUp(input),
            _ => new RemapDecision(false, Array.Empty<KeyboardOutputEvent>())
        };
    }

    public void ReplaceMappings(IReadOnlyList<KeyMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);

        var replacement = mappings.ToArray();
        for (var index = 0; index < replacement.Length; index++)
        {
            var mapping = replacement[index]
                ?? throw new ArgumentException("键位映射不能包含空项。", nameof(mappings));

            if (mapping.From.MatchesSource(mapping.To))
            {
                throw new ArgumentException("键位映射不能指向同一物理按键。", nameof(mappings));
            }

            for (var earlier = 0; earlier < index; earlier++)
            {
                if (mapping.From.MatchesSource(replacement[earlier].From))
                {
                    throw new ArgumentException("键位映射来源键不能重复。", nameof(mappings));
                }
            }
        }

        // Held sources retain their original target until their physical key-up.
        _mappings = replacement;
    }

    public IReadOnlyList<KeyboardOutputEvent> ReleaseAll()
    {
        var outputs = _heldTargets
            .Select(target => new KeyboardOutputEvent(target.Key, KeyTransition.Up))
            .ToArray();
        _heldSources.Clear();
        _heldTargets.Clear();
        return outputs;
    }

    private RemapDecision ProcessDown(KeyboardInputEvent input)
    {
        var heldIndex = FindHeldSource(input.Key);
        if (heldIndex >= 0)
        {
            var held = _heldSources[heldIndex];
            return input.IsRepeat
                ? new RemapDecision(true, new[] { new KeyboardOutputEvent(held.Target, KeyTransition.Down) })
                : new RemapDecision(true, Array.Empty<KeyboardOutputEvent>());
        }

        var mapping = _mappings.FirstOrDefault(candidate => candidate.From.MatchesSource(input.Key));
        if (mapping is null)
        {
            return new RemapDecision(false, Array.Empty<KeyboardOutputEvent>());
        }

        _heldSources.Add(new HeldSource(input.Key, mapping.To));
        var targetIndex = FindHeldTarget(mapping.To);
        if (targetIndex >= 0)
        {
            _heldTargets[targetIndex] = _heldTargets[targetIndex] with
            {
                ReferenceCount = _heldTargets[targetIndex].ReferenceCount + 1
            };
            return new RemapDecision(true, Array.Empty<KeyboardOutputEvent>());
        }

        _heldTargets.Add(new HeldTarget(mapping.To, 1));
        return new RemapDecision(true, new[] { new KeyboardOutputEvent(mapping.To, KeyTransition.Down) });
    }

    private RemapDecision ProcessUp(KeyboardInputEvent input)
    {
        var sourceIndex = FindHeldSource(input.Key);
        if (sourceIndex < 0)
        {
            return new RemapDecision(false, Array.Empty<KeyboardOutputEvent>());
        }

        var heldSource = _heldSources[sourceIndex];
        _heldSources.RemoveAt(sourceIndex);

        var targetIndex = FindHeldTarget(heldSource.Target);
        if (targetIndex < 0)
        {
            return new RemapDecision(true, Array.Empty<KeyboardOutputEvent>());
        }

        var heldTarget = _heldTargets[targetIndex];
        if (heldTarget.ReferenceCount > 1)
        {
            _heldTargets[targetIndex] = heldTarget with { ReferenceCount = heldTarget.ReferenceCount - 1 };
            return new RemapDecision(true, Array.Empty<KeyboardOutputEvent>());
        }

        _heldTargets.RemoveAt(targetIndex);
        return new RemapDecision(true, new[] { new KeyboardOutputEvent(heldTarget.Key, KeyTransition.Up) });
    }

    private int FindHeldSource(KeyStroke key)
    {
        for (var index = 0; index < _heldSources.Count; index++)
        {
            if (_heldSources[index].Source.MatchesSource(key))
            {
                return index;
            }
        }

        return -1;
    }

    private int FindHeldTarget(KeyStroke key)
    {
        for (var index = 0; index < _heldTargets.Count; index++)
        {
            if (_heldTargets[index].Key.MatchesSource(key))
            {
                return index;
            }
        }

        return -1;
    }

    private sealed record HeldSource(KeyStroke Source, KeyStroke Target);

    private sealed record HeldTarget(KeyStroke Key, int ReferenceCount);
}
