using System.Numerics;

namespace TallTales.Core.Combat;

public enum EnemyMood
{
    /// <summary>Standing about.</summary>
    Idle,
    /// <summary>Ambling somewhere near home, or heading back there after a chase.</summary>
    Wander,
    /// <summary>Just spotted someone: a beat to react before it comes for them.</summary>
    Notice,
    Chase,
    /// <summary>The warning before an attack, so the player can get out of the way.</summary>
    WindUp,
    Attack,
    /// <summary>Open to a counterattack after attacking.</summary>
    Recover,
    /// <summary>Stunned by a hit.</summary>
    Hurt,
    Down,
}

/// <summary>What an enemy can tell about the world this tick.</summary>
/// <param name="Self">Where its feet are.</param>
/// <param name="Home">Where it was put on the map.</param>
/// <param name="Target">The nearest party member still standing, if any.</param>
public readonly record struct Senses(Vector2 Self, Vector2 Home, Vector2? Target);

/// <summary>What an enemy wants to do this tick.</summary>
/// <param name="Velocity">How it wants to move, in pixels per second.</param>
/// <param name="Facing">Which way it's looking (not normalized; zero means no change).</param>
/// <param name="Hitting">Whether its attack can hit right now.</param>
/// <param name="Sweeping">The attack is a sweep all round rather than a lunge.</param>
/// <param name="Throw">On the one tick it lets go of a throw: the way it's thrown (see <see cref="EnemyDef.Throw"/>).</param>
public readonly record struct EnemyIntent(EnemyMood Mood, Vector2 Velocity, Vector2 Facing, bool Hitting, bool Sweeping = false, Vector2? Throw = null);

/// <summary>
/// An enemy's decisions, without the engine: it wanders near home, notices anyone who comes within
/// sight, chases, winds up, lunges, then stands open for a moment. A hit stuns it and makes it
/// come after the party; it gives up a chase that goes too far from home.
/// </summary>
public sealed class EnemyBrain(EnemyDef def, Random random)
{
    const float NoticeTime = 0.45f;
    const float WanderRadius = 40;
    const float Arrived = 3;

    public EnemyDef Def { get; } = def;
    public EnemyMood Mood { get; private set; } = EnemyMood.Idle;

    float timer = NextIdle(random);
    Vector2 wanderTo;
    Vector2 lunge;

    /// <summary>The attack being wound up is a sweep, not a lunge.</summary>
    bool sweep;

    /// <summary>The attack being wound up is a throw.</summary>
    bool throwing;

    /// <summary>Seconds until it can throw again.</summary>
    float throwCooldown;

    /// <summary>Heading home after giving up a chase; it doesn't look for trouble until it's there.</summary>
    bool returning;

    /// <summary>Seconds left unable to see anyone.</summary>
    float blind;

    /// <summary>How far it sees as a share of its usual sight: less in fog or dust (see <see cref="Maps.Weather.SightScale"/>).</summary>
    public float SightScale { get; set; } = 1;

    /// <summary>Whether it's blinded just now.</summary>
    public bool IsBlind => blind > 0;

    /// <summary>
    /// Can't see anyone for a while: it loses whoever it was after and wanders off home, and won't
    /// notice anyone until it can see again.
    /// </summary>
    public void Blind(float seconds) => blind = MathF.Max(blind, seconds);

    public EnemyIntent Think(Senses senses, float delta)
    {
        timer -= delta;
        blind = MathF.Max(0, blind - delta);
        throwCooldown = MathF.Max(0, throwCooldown - delta);
        var toTarget = senses.Target is { } t ? t - senses.Self : (Vector2?)null;
        var distance = toTarget?.Length() ?? float.PositiveInfinity;
        var sight = blind > 0 ? 0 : Def.Sight * SightScale;
        // Once it's after someone it keeps track of them a good way further, though fog cuts that too.
        var loseSight = blind > 0 ? 0 : Def.LoseSight * SightScale;

        switch (Mood)
        {
            case EnemyMood.Idle or EnemyMood.Wander when distance <= sight && !returning:
                Enter(EnemyMood.Notice, NoticeTime);
                return Stand(toTarget!.Value);

            case EnemyMood.Idle:
                if (timer > 0) return Stand(Vector2.Zero);
                var angle = random.NextSingle() * MathF.Tau;
                var reach = WanderRadius * MathF.Sqrt(random.NextSingle());
                wanderTo = senses.Home + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * reach;
                Enter(EnemyMood.Wander, 2.5f);
                return Think(senses, 0);

            case EnemyMood.Wander:
            {
                var way = wanderTo - senses.Self;
                if (way.Length() <= Arrived || timer <= 0)
                {
                    returning = false;
                    Enter(EnemyMood.Idle, NextIdle(random));
                    return Stand(Vector2.Zero);
                }
                return Move(way, Def.Speed);
            }

            case EnemyMood.Notice:
                if (toTarget is null || blind > 0) return GoHome(senses);
                if (timer > 0) return Stand(toTarget.Value);
                Mood = EnemyMood.Chase;
                return Think(senses, 0);

            case EnemyMood.Chase:
                if (toTarget is null || distance > loseSight || Vector2.Distance(senses.Self, senses.Home) > Def.Leash)
                    return GoHome(senses);
                if (distance <= Def.AttackRange || distance <= Def.SweepRange)
                {
                    sweep = distance <= Def.SweepRange;
                    throwing = false;
                    Enter(EnemyMood.WindUp, Def.WindUp);
                    return Stand(toTarget.Value);
                }
                // Too far to reach, near enough to throw at.
                if (Def.Throw is { } th && throwCooldown <= 0 && distance <= th.Range)
                {
                    sweep = false;
                    throwing = true;
                    Enter(EnemyMood.WindUp, Def.WindUp);
                    return Stand(toTarget.Value);
                }
                return Move(toTarget.Value, Def.ChaseSpeed);

            case EnemyMood.WindUp:
                if (timer > 0) return Stand(toTarget ?? Vector2.Zero);
                lunge = toTarget is { } aim && aim != Vector2.Zero ? Vector2.Normalize(aim) : Vector2.UnitY;
                if (throwing)
                {
                    // Let go: it stands while it throws, then recovers like after any attack.
                    throwCooldown = Def.Throw!.Cooldown;
                    Enter(EnemyMood.Attack, 0.15f);
                    return new EnemyIntent(EnemyMood.Attack, Vector2.Zero, lunge, Hitting: false, Throw: lunge);
                }
                Enter(EnemyMood.Attack, Def.AttackTime);
                return Attacking();

            case EnemyMood.Attack:
                if (timer > 0) return throwing ? Stand(lunge) : Attacking();
                Enter(EnemyMood.Recover, Def.Recover);
                return Stand(Vector2.Zero);

            case EnemyMood.Recover or EnemyMood.Hurt:
                if (timer > 0) return Stand(Vector2.Zero);
                if (toTarget is null || distance > loseSight) return GoHome(senses);
                Mood = EnemyMood.Chase;
                return Think(senses, 0);

            default:
                return Stand(Vector2.Zero);
        }
    }

    /// <summary>Knocked off its feet for a moment; it'll come after the party once it recovers.</summary>
    public void Hurt(float stun)
    {
        if (Mood == EnemyMood.Down) return;
        returning = false;
        Enter(EnemyMood.Hurt, stun);
    }

    public void Down() => Mood = EnemyMood.Down;

    /// <summary>Its attack connected: the lunge stops there and it recovers.</summary>
    public void Landed()
    {
        if (Mood == EnemyMood.Attack) Enter(EnemyMood.Recover, Def.Recover);
    }

    /// <summary>A lunge carries it at the target; a sweep stays put and hits all round.</summary>
    EnemyIntent Attacking() => new(Mood, sweep ? Vector2.Zero : lunge * Def.AttackSpeed, lunge, Hitting: true, Sweeping: sweep);

    EnemyIntent GoHome(Senses senses)
    {
        wanderTo = senses.Home;
        returning = true;
        Enter(EnemyMood.Wander, 6);
        return Move(senses.Home - senses.Self, Def.Speed);
    }

    EnemyIntent Move(Vector2 way, float speed) =>
        way == Vector2.Zero ? Stand(Vector2.Zero) : new EnemyIntent(Mood, Vector2.Normalize(way) * speed, way, Hitting: false);

    EnemyIntent Stand(Vector2 look) => new(Mood, Vector2.Zero, look, Hitting: false);

    void Enter(EnemyMood mood, float seconds)
    {
        Mood = mood;
        timer = seconds;
    }

    static float NextIdle(Random random) => 0.8f + random.NextSingle() * 1.4f;
}
