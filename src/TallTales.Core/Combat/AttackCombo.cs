namespace TallTales.Core.Combat;

/// <summary>One swing of a combo.</summary>
/// <param name="Power">Base damage, before attack and defense.</param>
/// <param name="WindUp">Seconds before the swing can hit.</param>
/// <param name="Active">Seconds the swing can hit for.</param>
/// <param name="Recover">Seconds after, during which the next swing can be chained.</param>
/// <param name="Knockback">How hard a hit pushes the target, in pixels per second.</param>
/// <param name="Lunge">How far forward the swing carries the attacker, as a burst of speed.</param>
public sealed record AttackStep(int Power, float WindUp, float Active, float Recover, float Knockback, float Lunge)
{
    public float Duration => WindUp + Active + Recover;
}

public enum SwingPhase { None, WindUp, Active, Recover }

/// <summary>What happened during a <see cref="AttackCombo.Tick"/>; several can happen at once.</summary>
[Flags]
public enum ComboEvent
{
    None = 0,
    /// <summary>A swing began (the first, or the next in a chain).</summary>
    SwingStarted = 1,
    /// <summary>The swing can hit from now.</summary>
    HitStarted = 2,
    /// <summary>The swing can no longer hit.</summary>
    HitEnded = 4,
    /// <summary>The combo is over and the attacker is free.</summary>
    Ended = 8,
}

/// <summary>
/// A chain of swings on the attack button. Pressing during a swing queues the next one, which
/// starts as soon as the current swing stops hitting; pressing during the recovery starts it at
/// once. After the last swing, or if nobody presses in time, the combo ends.
/// </summary>
public sealed class AttackCombo(IReadOnlyList<AttackStep> steps)
{
    /// <summary>Two quick cuts and a heavy third that knocks the target back.</summary>
    public static readonly IReadOnlyList<AttackStep> Basic =
    [
        new(Power: 6, WindUp: 0.05f, Active: 0.08f, Recover: 0.20f, Knockback: 90, Lunge: 50),
        new(Power: 6, WindUp: 0.05f, Active: 0.08f, Recover: 0.20f, Knockback: 90, Lunge: 50),
        new(Power: 10, WindUp: 0.10f, Active: 0.10f, Recover: 0.35f, Knockback: 220, Lunge: 90),
    ];

    /// <summary>A battle attack: one good swing, since a turn is one action.</summary>
    public static readonly IReadOnlyList<AttackStep> Single =
    [
        new(Power: 12, WindUp: 0.1f, Active: 0.1f, Recover: 0.3f, Knockback: 180, Lunge: 70),
    ];

    public IReadOnlyList<AttackStep> Steps { get; } = steps.Count > 0 ? steps : throw new ArgumentException("A combo needs at least one swing.", nameof(steps));

    /// <summary>Which swing is under way, from 1; 0 when not attacking.</summary>
    public int Step { get; private set; }

    public SwingPhase Phase { get; private set; }

    public AttackStep? Current => Step > 0 ? Steps[Step - 1] : null;

    public bool IsAttacking => Phase != SwingPhase.None;

    float time;
    bool queued;

    /// <summary>The attack button was pressed.</summary>
    /// <returns>Events, if this started a swing right away.</returns>
    public ComboEvent Press()
    {
        switch (Phase)
        {
            case SwingPhase.None:
                return Begin(1);
            case SwingPhase.Recover when Step < Steps.Count:
                return Begin(Step + 1);
            case SwingPhase.WindUp or SwingPhase.Active when Step < Steps.Count:
                queued = true;
                break;
        }
        return ComboEvent.None;
    }

    public ComboEvent Tick(float delta)
    {
        var events = ComboEvent.None;
        time += delta;
        while (Current is { } step)
        {
            var length = Phase switch { SwingPhase.WindUp => step.WindUp, SwingPhase.Active => step.Active, _ => step.Recover };
            if (time < length) break;
            time -= length;
            switch (Phase)
            {
                case SwingPhase.WindUp:
                    Phase = SwingPhase.Active;
                    events |= ComboEvent.HitStarted;
                    break;
                case SwingPhase.Active:
                    events |= ComboEvent.HitEnded;
                    if (queued && Step < Steps.Count)
                    {
                        events |= Begin(Step + 1);
                        break;
                    }
                    Phase = SwingPhase.Recover;
                    break;
                default:
                    Reset();
                    events |= ComboEvent.Ended;
                    break;
            }
        }
        return events;
    }

    /// <summary>Stops the combo at once, e.g. when the attacker is hit or dodges.</summary>
    /// <returns><see cref="ComboEvent.HitEnded"/> if the swing could hit when it was cut off.</returns>
    public ComboEvent Cancel()
    {
        var events = Phase == SwingPhase.Active ? ComboEvent.HitEnded : ComboEvent.None;
        if (IsAttacking) events |= ComboEvent.Ended;
        Reset();
        return events;
    }

    ComboEvent Begin(int step)
    {
        var events = Phase == SwingPhase.Active ? ComboEvent.HitEnded : ComboEvent.None;
        Step = step;
        Phase = SwingPhase.WindUp;
        time = 0;
        queued = false;
        return events | ComboEvent.SwingStarted;
    }

    void Reset()
    {
        Step = 0;
        Phase = SwingPhase.None;
        time = 0;
        queued = false;
    }
}
