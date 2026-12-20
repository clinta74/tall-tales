using System.Diagnostics.CodeAnalysis;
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
/// <param name="Facing">Which way it's looking (zero: it sees all round alike).</param>
public readonly record struct Senses(Vector2 Self, Vector2 Home, Vector2? Target, Vector2 Facing = default);

/// <summary>What an enemy wants to do this tick.</summary>
/// <param name="Velocity">How it wants to move, in pixels per second.</param>
/// <param name="Facing">Which way it's looking (not normalized; zero means no change).</param>
/// <param name="Hitting">Whether its attack can hit right now.</param>
/// <param name="Sweeping">The attack is a sweep all round rather than a lunge.</param>
/// <param name="Throw">On the one tick it lets go of a throw: the way it's thrown (see <see cref="EnemyDef.Throw"/>).</param>
public readonly record struct EnemyIntent(EnemyMood Mood, Vector2 Velocity, Vector2 Facing, bool Hitting, bool Sweeping = false, Vector2? Throw = null);

/// <summary>
/// An enemy's decisions, without the engine: it wanders near home, notices anyone who comes within
/// sight, chases, winds up, lunges, then stands open for a moment. Hits wear down its poise and
/// only stagger it once that breaks; after a stagger it can't be staggered again for a while, so
/// it always gets its turn. Any hit makes it come after the party; it gives up a chase that goes
/// too far from home.
/// </summary>
public sealed class EnemyBrain(EnemyDef def, Random random)
{
    const float NoticeTime = 0.45f;

    /// <summary>
    /// How far it sees behind it, as a share of its sight: anyone can creep up on something from
    /// behind (and in a battle, catching it unawares gets the party the first strike).
    /// </summary>
    public const float RearSight = 0.5f;
    const float WanderRadius = 40;
    const float Arrived = 3;

    /// <summary>Seconds a broken poise leaves it reeling.</summary>
    public const float StaggerTime = 0.6f;

    /// <summary>Seconds after a stagger before it can be staggered again (longer for a boss).</summary>
    public const float StaggerGuard = 2.2f, BossStaggerGuard = 4f;

    /// <summary>Seconds without being hit before its poise comes back.</summary>
    public const float PoiseRecovers = 2f;

    /// <summary>A counter's wind-up, as a share of its usual one.</summary>
    public const float CounterWindUp = 0.55f;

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

    /// <summary>Its poise as a share of what it's defined with (the difficulty's <see cref="Options.DifficultyRules.Poise"/>).</summary>
    public float PoiseScale { get; set; } = 1;

    /// <summary>Hitting left to do before it staggers; below 0 until it's first needed.</summary>
    public float Poise { get; private set; } = -1;

    float MaxPoise => MathF.Max(1, Def.Poise * PoiseScale);

    /// <summary>Seconds left in which it can't be staggered again.</summary>
    public float Steady { get; private set; }

    /// <summary>
    /// In a battle, where time between blows means turns, not seconds: its poise only comes back
    /// when it takes its turn (<see cref="TakesTurn"/>), and a stagger leaves it
    /// <see cref="Broken"/> until then.
    /// </summary>
    public bool TurnBased { get; set; }

    /// <summary>In a battle: its poise broke, and it's open until its next turn (no dodging, no guarding, hits land harder).</summary>
    public bool Broken { get; private set; }

    /// <summary>How much poise it has left, from 1 (steady) to 0 (broken).</summary>
    public float PoiseShare => Broken ? 0 : Poise < 0 ? 1 : Math.Clamp(Poise / MaxPoise, 0, 1);

    /// <summary>Its turn in a battle: it gathers itself, and its poise is back in full.</summary>
    public void TakesTurn()
    {
        Broken = false;
        Poise = MaxPoise;
        Steady = 0;
    }

    /// <summary>Seconds since it was last hit.</summary>
    float sinceHit = float.PositiveInfinity;

    /// <summary>Getting its feet back from a stagger rather than a forced stun.</summary>
    bool staggered;

    /// <summary>Has circled its prey since it last attacked (a pack hunter).</summary>
    bool circled;

    /// <summary>Seconds left circling, and which way round.</summary>
    float circling;
    float circleWay = 1;

    /// <summary>The attack being wound up is a counter.</summary>
    public bool Countering { get; private set; }

    /// <summary>Whether it's blinded just now.</summary>
    public bool IsBlind => blind > 0;

    /// <summary>
    /// Can't see anyone for a while: it loses whoever it was after and wanders off home, and won't
    /// notice anyone until it can see again.
    /// </summary>
    public void Blind(float seconds) => blind = MathF.Max(blind, seconds);

    /// <summary>How far it sees toward someone: all its sight ahead or to the side, less behind.</summary>
    static float Sees(Vector2? toTarget, Vector2 facing, float sight)
    {
        if (toTarget is not { } to || facing == Vector2.Zero || to.LengthSquared() < 1) return sight;
        return Vector2.Dot(Vector2.Normalize(to), Vector2.Normalize(facing)) < -0.3f ? sight * RearSight : sight;
    }

    public EnemyIntent Think(Senses senses, float delta)
    {
        timer -= delta;
        blind = MathF.Max(0, blind - delta);
        throwCooldown = MathF.Max(0, throwCooldown - delta);
        Steady = MathF.Max(0, Steady - delta);
        sinceHit += delta;
        if (Poise < 0 || sinceHit >= PoiseRecovers) Poise = MaxPoise;
        var toTarget = senses.Target is { } t ? t - senses.Self : (Vector2?)null;
        var distance = toTarget?.Length() ?? float.PositiveInfinity;
        var sight = blind > 0 ? 0 : Def.Sight * SightScale;
        // Once it's after someone it keeps track of them a good way further, though fog cuts that too.
        var loseSight = blind > 0 ? 0 : Def.LoseSight * SightScale;

        switch (Mood)
        {
            case EnemyMood.Idle or EnemyMood.Wander when distance <= Sees(toTarget, senses.Facing, sight) && !returning:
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
                if (GivesUp(toTarget, distance, loseSight, senses)) return GoHome(senses);
                if (distance <= Def.AttackRange || distance <= Def.SweepRange)
                {
                    circling = 0;
                    WindUp(distance, Def.WindUp);
                    return Stand(toTarget.Value);
                }
                // A pack hunter circles round before it goes in, so the pack comes from all sides.
                if (Def.Pack && !circled && distance <= Def.AttackRange * 3.5f)
                {
                    circled = true;
                    circling = 0.7f + random.NextSingle() * 0.8f;
                    circleWay = random.Next(2) == 0 ? -1 : 1;
                }
                if (circling > 0)
                {
                    circling -= delta;
                    var away = Vector2.Normalize(toTarget.Value);
                    var round = new Vector2(-away.Y, away.X) * circleWay;
                    // Keeps a little way off while it goes round.
                    var keep = (distance - Def.AttackRange * 2.2f) / (Def.AttackRange * 2.2f);
                    return Move(round + away * Math.Clamp(keep, -0.6f, 0.6f), Def.ChaseSpeed * 0.85f);
                }
                // Too far to reach, near enough to throw at.
                if (Def.Throw is { } th && throwCooldown <= 0 && distance <= th.Range)
                {
                    sweep = false;
                    throwing = true;
                    Countering = false;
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
                    Fighting = true;
                    Enter(EnemyMood.Attack, 0.15f);
                    return new EnemyIntent(EnemyMood.Attack, Vector2.Zero, lunge, Hitting: false, Throw: lunge);
                }
                Fighting = true;
                Enter(EnemyMood.Attack, Def.AttackTime);
                return Attacking();

            case EnemyMood.Attack:
                if (timer > 0) return throwing ? Stand(lunge) : Attacking();
                Countering = false;
                circled = false;
                Enter(EnemyMood.Recover, Def.Recover);
                return Stand(Vector2.Zero);

            case EnemyMood.Hurt when timer <= 0 && staggered && Def.Counters && toTarget is { } back && distance <= Def.AttackRange * 1.8f:
                // Back on its feet and straight at whoever knocked it down.
                staggered = false;
                circled = true;
                WindUp(distance, Def.WindUp * CounterWindUp);
                Countering = true;
                return Stand(back);

            case EnemyMood.Recover or EnemyMood.Hurt:
                if (timer > 0) return Stand(Vector2.Zero);
                staggered = false;
                circled = false;
                if (GivesUp(toTarget, distance, loseSight, senses)) return GoHome(senses);
                Mood = EnemyMood.Chase;
                return Think(senses, 0);

            default:
                return Stand(Vector2.Zero);
        }
    }

    /// <summary>
    /// A hit landed. It takes <paramref name="poiseDamage"/> off its poise, and staggers once that
    /// breaks; a <paramref name="forced"/> stun (a lasso, a net, being caught in the open) staggers
    /// it however steady it is. Either way it can't be staggered again for a while. A hit that
    /// doesn't stagger it doesn't stop it, though anything idling comes after the party.
    /// </summary>
    /// <param name="stun">Seconds a stagger lasts, at the least.</param>
    /// <returns>Whether it staggered.</returns>
    public bool Hurt(float stun, float poiseDamage, bool forced = false)
    {
        if (Mood == EnemyMood.Down) return false;
        returning = false;
        Fighting = true;
        sinceHit = 0;
        if (Poise < 0) Poise = MaxPoise;
        if (!forced)
        {
            // Already broken, it can't break again until it's had its turn; nor while it's steady.
            if (TurnBased ? Broken : Steady > 0) return Shrug();
            Poise -= poiseDamage;
            if (Poise > 0) return Shrug();
        }
        else if (TurnBased && Broken) return Shrug();
        Poise = TurnBased ? 0 : MaxPoise;
        Broken = TurnBased;
        Steady = Def.Boss ? BossStaggerGuard : StaggerGuard;
        staggered = !forced;
        Countering = false;
        circling = 0;
        Enter(EnemyMood.Hurt, MathF.Max(stun, StaggerTime));
        return true;
    }

    /// <summary>Takes the hit and carries on; anything not yet after the party is now.</summary>
    bool Shrug()
    {
        if (Mood is EnemyMood.Idle or EnemyMood.Wander or EnemyMood.Notice) Mood = EnemyMood.Chase;
        return false;
    }

    /// <summary>
    /// Whether a guarding enemy blocks a hit from <paramref name="toAttacker"/> (the way to whoever
    /// hit it) while facing <paramref name="facing"/>: only from in front, and not while it's
    /// attacking, recovering or reeling.
    /// </summary>
    public bool Blocks(Vector2 facing, Vector2 toAttacker)
    {
        if (!Def.Guards || Mood is EnemyMood.Attack or EnemyMood.Recover or EnemyMood.Hurt or EnemyMood.Down) return false;
        if (facing == Vector2.Zero || toAttacker == Vector2.Zero) return false;
        return Vector2.Dot(Vector2.Normalize(facing), Vector2.Normalize(toAttacker)) > 0.35f;
    }

    public void Down() => Mood = EnemyMood.Down;

    /// <summary>
    /// Waiting its turn in a battle: it doesn't move or decide anything, and a stagger's reel wears
    /// off. Its poise doesn't come back with time here (see <see cref="TurnBased"/>), only with its turn.
    /// </summary>
    public void Wait(float delta)
    {
        timer -= delta;
        blind = MathF.Max(0, blind - delta);
        if (!TurnBased)
        {
            Steady = MathF.Max(0, Steady - delta);
            sinceHit += delta;
            if (Poise < 0 || sinceHit >= PoiseRecovers) Poise = MaxPoise;
        }
        else if (Poise < 0) Poise = MaxPoise;
        if (Mood is EnemyMood.Down) return;
        if (Mood is EnemyMood.Hurt or EnemyMood.Recover or EnemyMood.Attack or EnemyMood.WindUp && timer > 0) return;
        Mood = EnemyMood.Chase;
        staggered = false;
        Countering = false;
    }

    /// <summary>Whether it's reeling from a stagger.</summary>
    public bool IsReeling => Mood == EnemyMood.Hurt;

    /// <summary>Starts or ends an attack in a battle, so guarding and staggers know what it's doing.</summary>
    public void Battling(EnemyMood mood, float seconds)
    {
        if (Mood is EnemyMood.Down or EnemyMood.Hurt) return;
        Enter(mood, seconds);
    }

    /// <summary>Its attack connected: the lunge stops there and it recovers.</summary>
    public void Landed()
    {
        if (Mood == EnemyMood.Attack) Enter(EnemyMood.Recover, Def.Recover);
    }

    /// <summary>A lunge carries it at the target; a sweep stays put and hits all round.</summary>
    EnemyIntent Attacking() => new(Mood, sweep ? Vector2.Zero : lunge * Def.AttackSpeed, lunge, Hitting: true, Sweeping: sweep);

    void WindUp(float distance, float seconds)
    {
        sweep = distance <= Def.SweepRange;
        throwing = false;
        Countering = false;
        Enter(EnemyMood.WindUp, seconds);
    }

    /// <summary>
    /// Whether it gives up on whoever it's after. Before a fight it lets them go once they're out
    /// of sight or it's strayed too far from home. Once it's in a fight (it's struck or been
    /// struck) it stays in it, however far from home, unless they get well away or it can't see.
    /// </summary>
    bool GivesUp([NotNullWhen(false)] Vector2? toTarget, float distance, float loseSight, Senses senses)
    {
        if (toTarget is null || blind > 0) return true;
        if (Fighting) return distance > loseSight * FightingSight;
        return distance > loseSight || Vector2.Distance(senses.Self, senses.Home) > Def.Leash;
    }

    /// <summary>In a fight, it keeps after them this many times further than it usually would.</summary>
    public const float FightingSight = 2.5f;

    /// <summary>Has struck or been struck since it last went home: it won't run off now.</summary>
    public bool Fighting { get; private set; }

    EnemyIntent GoHome(Senses senses)
    {
        Fighting = false;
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
