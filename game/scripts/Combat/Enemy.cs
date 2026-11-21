using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using TallTales.Core.Tactics;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>
/// A critter on the field. <see cref="EnemyBrain"/> decides what it does; this moves the body,
/// plays the sprite, shows the "!" and the shudder before an attack, and lunges (or sweeps) with
/// its hitbox. Big enemies are the same body drawn and sized up.
/// </summary>
public partial class Enemy : Combatant
{
    const float LungeKnockback = 170;
    const float HurtStun = 0.35f;

    /// <summary>What kind of enemy. Set before it enters the tree.</summary>
    public EnemyDef Def { get; set; } = null!;

    /// <summary>Where it wanders around and goes back to.</summary>
    public Vector2 Home { get; set; }

    /// <summary>Where the map put it, with any flag it sets when beaten. Set before it enters the tree.</summary>
    public EnemySpawn Spawn { get; set; } = null!;

    /// <summary>Beaten: raised once, as it falls.</summary>
    public event Action<Enemy>? Defeated;

    /// <summary>Who it can go after.</summary>
    public Func<IEnumerable<PartyMember>> Targets { get; set; } = () => [];

    /// <summary>Who the player is steering, for a lurker to stalk (see <see cref="Lurker"/>).</summary>
    public Func<PartyMember?> Steered { get; set; } = () => null;

    /// <summary>The party member it's going after, if any.</summary>
    public PartyMember? Target { get; private set; }

    public int Hp => hp;

    /// <summary>How the party's companions see it.</summary>
    public EnemyView View => new(GetInstanceId(), ToCore(GlobalPosition), hp, Def.MaxHp, mood == EnemyMood.WindUp, Target?.State.Id);

    public override int Attack => Def.Attack;
    public override int Defense => Def.Defense;
    public override bool IsDown => hp <= 0;
    protected override bool ResistsPull => Def.Boss || Def.Heavy;
    protected override float KnockbackTaken => Def.KnockbackTaken;
    protected override uint HurtLayer => PhysicsLayers.EnemyHurt;
    protected override uint TargetLayer => PhysicsLayers.PartyHurt;
    protected override Color DamageColor => DamageNumber.Dealt;

    EnemyBrain brain = null!;
    EnemyMood mood;
    /// <summary>The last hit staggered it.</summary>
    bool flinched;
    /// <summary>The last hit was blocked.</summary>
    bool blocked;
    NoticeMark notice = null!;
    int hp;
    Lurker? lurker;
    bool wasHidden = true;

    public override void _Ready()
    {
        base._Ready();
        hp = Def.MaxHp;
        // Everything scales together: sprite, shadow, feet, hurtbox and hitbox.
        Scale = Vector2.One * Def.Scale;
        brain = new EnemyBrain(Def, new Random((int)GetInstanceId()));
        if (Def.Lurks) lurker = new Lurker();
        Sprite.Sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(Def.Look));
        notice = new NoticeMark { Position = new Vector2(0, -22) };
        notice.Scale = Vector2.One / Def.Scale;
        AddChild(notice);
        AddChild(new FoeBars { Name = "FoeBars", Owner_ = this });
        Hitbox.Landed += target =>
        {
            // Bounce off whoever it hit rather than charging on through them.
            brain.Landed();
            // A battle lunge stops where it connects.
            battleLunge = 0;
            var away = GlobalPosition - target.GlobalPosition;
            Knockback = (away == Vector2.Zero ? Vector2.Up : away.Normalized()) * 90;
        };
    }

    // ---- Battles (see BattleDirector) -----------------------------------------------------------

    /// <summary>Spotted the party, or was hit by them, outside a battle: <c>true</c> if they struck first.</summary>
    public event Action<Enemy, bool>? Engaged;

    /// <summary>Its poise broke.</summary>
    public event Action<Enemy>? Staggered;

    /// <summary>In a battle: it does nothing of its own accord, only what the battle tells it.</summary>
    public bool InBattle { get; private set; }

    /// <summary>Whether fights on its map are battles (so it never strikes outside one). Set by the game.</summary>
    public Func<bool> TurnBased { get; set; } = () => false;

    /// <summary>Held still while a battle goes on that it isn't part of.</summary>
    public bool Frozen { get; set; }

    /// <summary>Whether a battle's on (anything not in it holds still, even if it turned up after it began). Set by the game.</summary>
    public Func<bool> BattleOn { get; set; } = () => false;

    /// <summary>Where it's walking to in a battle; null to stand.</summary>
    public Vector2? BattleGoal
    {
        get => route.Goal;
        set => route.Set(value, GlobalPosition, GetParent()?.GetParent() as FieldMap);
    }

    readonly BattleRoute route = new();

    /// <summary>What it faces while it stands in a battle.</summary>
    public Vector2? BattleLook { get; set; }

    /// <summary>Reeling from a stagger.</summary>
    public bool IsReeling => brain.IsReeling;

    /// <summary>Close enough to where it's walking to.</summary>
    public bool AtGoal => route.Done;

    float battleLunge;
    Vector2 lungeTo;
    float engageAgain;
    Vector2 lungeWay;
    bool battleWinding;

    /// <summary>In a battle: its poise broke, and it's open until its next turn.</summary>
    public bool IsBroken => brain.Broken;

    /// <summary>How much poise it has left, 1 to 0, for the bar over it in a battle.</summary>
    public float PoiseShare => brain.PoiseShare;

    /// <summary>Its health, 1 to 0.</summary>
    public float HpShare => Def.MaxHp <= 0 ? 0 : hp / (float)Def.MaxHp;

    /// <summary>Can't see just now (a blinding tech).</summary>
    public bool IsBlind => brain.IsBlind;

    /// <summary>In a battle: how full its turn gauge is, 0 to 1 (kept up to date by the battle).</summary>
    public float BattleGauge { get; set; }

    /// <summary>Its turn in a battle has come: its poise is back.</summary>
    public void TakesTurn() => brain.TakesTurn();

    public void JoinBattle()
    {
        InBattle = true;
        brain.TurnBased = true;
        Frozen = false;
        BattleGoal = null;
        Target = null;
        Hitbox.End();
        Sprite.Release();
        notice.Visible = false;
    }

    /// <summary>Out of the battle (it ended, or the party ran): <paramref name="lost"/> sends it off home, having lost track of them.</summary>
    public void LeaveBattle(bool lost)
    {
        InBattle = false;
        brain.TurnBased = false;
        brain.TakesTurn();
        BattleGoal = null;
        BattleLook = null;
        battleLunge = 0;
        battleWinding = false;
        Hitbox.End();
        notice.Visible = true;
        if (lost) Blind(BattleRules.Grace);
    }

    /// <summary>The shudder before it strikes.</summary>
    public void WindUp()
    {
        brain.Battling(EnemyMood.WindUp, Def.WindUp + 1);
        battleWinding = true;
        Sprite.Hold(Act.Attack, 0);
    }

    /// <summary>
    /// Lets go at <paramref name="at"/>: a lunge that stops just short of it, or a throw that lands
    /// on it. Neither hurts anyone by itself: in a battle the blow's already decided, and the
    /// battle applies it.
    /// </summary>
    /// <returns>Seconds until the blow arrives.</returns>
    public double Strike(Vector2 at)
    {
        battleWinding = false;
        brain.Battling(EnemyMood.Attack, Def.AttackTime + 1);
        var way = at - GlobalPosition;
        if (Def.Throw is { } thrown)
        {
            Sprite.Perform(Act.Attack, 0.3, from: 1);
            var flight = way.Length() / thrown.Speed;
            Projectile.Throw(GetParent(), GlobalPosition, way, thrown, Def.Attack, landsAt: way.Length());
            return flight;
        }
        Sprite.Perform(Act.Attack, Def.AttackTime, from: 1);
        lungeWay = way.Normalized();
        lungeTo = at - lungeWay * (10 + 4 * Def.Scale);
        battleLunge = Def.AttackTime;
        return Math.Min(Def.AttackTime, Math.Max(0, (lungeTo - GlobalPosition).Length()) / Def.AttackSpeed);
    }

    /// <summary>A sweep all round, shown (the battle decides who it catches).</summary>
    public void SweepShow()
    {
        battleWinding = false;
        brain.Battling(EnemyMood.Attack, Def.AttackTime + 1);
        Sprite.Perform(Act.Attack, Def.AttackTime, from: 1);
        TechFlash.Ring(GetParent(), GlobalPosition, Def.SweepRange + 8, heal: false, Def.AttackTime);
        Sound.Play("swing", -2);
    }

    /// <summary>The way it faces, as a unit vector.</summary>
    public Vector2 FacingWay
    {
        get
        {
            var (x, y) = Sprite.Facing.Direction();
            return new Vector2(x, y).Normalized();
        }
    }

    /// <summary>After the party: chasing them, or in a battle with them.</summary>
    public bool Engaging => Target is not null || InBattle;

    /// <summary>A hop back, showing a dodge a battle has already decided.</summary>
    public void Hop(Vector2 from)
    {
        var away = GlobalPosition - from;
        Knockback = (away == Vector2.Zero ? Vector2.Up : away.Normalized()) * 140;
    }

    void EndStrikeQuietly()
    {
        battleWinding = false;
        battleLunge = 0;
        Hitbox.End();
        Sprite.Release();
    }

    /// <summary>Done striking: it can be guarded against again once it's back.</summary>
    public void EndStrike()
    {
        battleWinding = false;
        battleLunge = 0;
        Hitbox.End();
        brain.Battling(EnemyMood.Chase, 0);
    }

    void BattleTick(float dt)
    {
        if (InBattle) brain.Wait(dt);
        var velocity = Vector2.Zero;
        if (battleLunge > 0)
        {
            battleLunge -= dt;
            // Up to the target and no further.
            var left = (lungeTo - GlobalPosition).Dot(lungeWay);
            velocity = left > 1 ? lungeWay * Mathf.Min(Def.AttackSpeed, left / Math.Max(dt, 0.001f)) : Vector2.Zero;
        }
        else if (InBattle && !brain.IsReeling && route.Next(GlobalPosition, dt) is { } next)
        {
            var toward = next - GlobalPosition;
            velocity = toward.Normalized() * Mathf.Min(Def.ChaseSpeed * BattleRules.MoveScale, toward.Length() * 8);
        }
        Velocity = velocity + Knockback;
        Slide();
        var look = velocity != Vector2.Zero ? velocity : BattleLook is { } at ? at - GlobalPosition : Vector2.Zero;
        if (look != Vector2.Zero && battleLunge <= 0) Sprite.Pose(FacingRules.FromMovement(look.X, look.Y, Sprite.Facing), walking: velocity != Vector2.Zero);
        else if (battleLunge <= 0) Sprite.Pose(Sprite.Facing, walking: false);
        Sprite.Position = battleWinding ? new Vector2(Time.GetTicksMsec() / 40 % 2 == 0 ? -1 : 1, 0) : Vector2.Zero;
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        TickCombat(dt);
        if (IsDown)
        {
            // Sliding to a stop, knocked flying by the last hit.
            Velocity = Knockback;
            Slide();
            return;
        }
        if (InBattle || Frozen || BattleOn())
        {
            BattleTick(dt);
            return;
        }

        // Fog and dust cut how far it sees.
        brain.SightScale = GetParent()?.GetParent() is FieldMap field ? field.Weather.SightScale : 1;
        brain.PoiseScale = Settings.Rules.Poise;
        var target = Targets().Where(m => !m.IsDown && m.IsInsideTree()).MinBy(m => m.GlobalPosition.DistanceSquaredTo(GlobalPosition));
        if (lurker is not null && Steered() is { IsDown: false } steered && steered.IsInsideTree())
            target = Lurk(steered, dt);
        var intent = brain.Think(new Senses(ToCore(GlobalPosition), ToCore(Home), target is null ? null : ToCore(target.GlobalPosition), ToCore(FacingWay)), dt);
        // Only counts as after someone once it has noticed them.
        Target = intent.Mood is EnemyMood.Idle or EnemyMood.Wander ? null : target;
        // After someone and no battle yet (one couldn't start the moment it noticed them): keep asking.
        if (Target is not null && (engageAgain -= dt) <= 0)
        {
            engageAgain = 0.25f;
            Engaged?.Invoke(this, false);
        }
        // Where fights are battles, nothing lands a blow outside one: it stands off and waits for the battle.
        if (TurnBased() && intent.Mood is EnemyMood.WindUp or EnemyMood.Attack or EnemyMood.Recover)
        {
            Engaged?.Invoke(this, false);
            // It keeps coming (a thrower winds up from well off) until it's close enough for the battle.
            var come = target is null ? NVector2.Zero : ToCore(target.GlobalPosition - GlobalPosition);
            var closing = come.Length() > BattleRules.StartRange * 0.8f ? NVector2.Normalize(come) * Def.ChaseSpeed : NVector2.Zero;
            intent = intent with { Mood = EnemyMood.Chase, Velocity = closing, Facing = come, Hitting = false, Throw = null };
        }
        if (intent.Mood != mood) Changed(mood, intent);

        var velocity = new Vector2(intent.Velocity.X, intent.Velocity.Y);
        Velocity = velocity + Knockback;
        Slide();

        if (intent.Facing != NVector2.Zero) Sprite.Pose(FacingRules.FromMovement(intent.Facing.X, intent.Facing.Y, Sprite.Facing), walking: velocity != Vector2.Zero);
        else Sprite.Pose(Sprite.Facing, walking: velocity != Vector2.Zero);

        // A shudder while winding up: the tell to get out of the way.
        Sprite.Position = intent.Mood == EnemyMood.WindUp ? new Vector2(Time.GetTicksMsec() / 40 % 2 == 0 ? -1 : 1, 0) : Vector2.Zero;
    }

    void Changed(EnemyMood from, EnemyIntent intent)
    {
        mood = intent.Mood;
        if (from == EnemyMood.Attack) Hitbox.End();
        // A wind-up cut short (by a hit, say) lets go of its pose.
        if (from == EnemyMood.WindUp && intent.Mood != EnemyMood.Attack && intent.Mood != EnemyMood.Hurt) Sprite.Release();
        switch (intent.Mood)
        {
            case EnemyMood.WindUp:
                Sprite.Hold(Act.Attack, 0);
                // A counter comes quick: the "!" is the only warning.
                if (brain.Countering) notice.Flash(0.4);
                break;
            case EnemyMood.Notice:
                notice.Flash(0.6);
                Engaged?.Invoke(this, false);
                break;
            case EnemyMood.Attack when intent.Throw is { } aim:
                // Let fly at whoever it's after, from where it stands.
                Sprite.Perform(Act.Attack, 0.3, from: 1);
                Projectile.Throw(GetParent(), GlobalPosition, new Vector2(aim.X, aim.Y), Def.Throw!, Def.Attack);
                break;
            case EnemyMood.Attack when intent.Sweeping:
                Sprite.Perform(Act.Attack, Def.AttackTime, from: 1);
                // Radius in the enemy's own (scaled) space, so it covers SweepRange in the world.
                var radius = (Def.SweepRange + 8) / Def.Scale;
                Hitbox.Begin(new CircleShape2D { Radius = radius }, new Transform2D(0, new Vector2(0, -6)),
                    () => new Hit(Def.SweepPower, Def.Attack, LungeKnockback * 1.3f, GlobalPosition));
                TechFlash.Ring(GetParent(), GlobalPosition, Def.SweepRange + 8, heal: false, Def.AttackTime);
                break;
            case EnemyMood.Attack:
                Sprite.Perform(Act.Attack, Def.AttackTime, from: 1);
                Hitbox.Begin(BodyArea.Grow(2), () => new Hit(Def.Power, Def.Attack, LungeKnockback, GlobalPosition));
                break;
        }
    }

    /// <summary>
    /// The Hidebehind stalks whoever's being steered from behind. At their back it's a faint shimmer
    /// that nothing can hurt; if they turn to face it, it slips round behind them again. When the
    /// player switches who they steer, it's caught in the open for a moment, solid and hittable.
    /// </summary>
    /// <returns>Who it's after: always the one being steered.</returns>
    PartyMember Lurk(PartyMember steered, float delta)
    {
        var facing = steered.Facing.Direction() is var (fx, fy) ? new NVector2(fx, fy) : NVector2.UnitY;
        var step = lurker!.Tick(steered.State.Id, ToCore(steered.GlobalPosition), facing, ToCore(GlobalPosition), delta);
        Home = new Vector2(step.Spot.X, step.Spot.Y);
        if (step.Slip)
        {
            // Turned round on it: it's gone, and behind you again.
            GlobalPosition = Home;
            Knockback = Vector2.Zero;
        }
        if (step.Hidden) Invulnerable = Math.Max(Invulnerable, 0.1);
        if (wasHidden && !step.Hidden)
        {
            // Caught in the open: it reels, and everyone can see it.
            brain.Hurt(0.7f, 0, forced: true);
            DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -34 * Def.Scale), "CAUGHT OUT!", new Color("ffe080"));
        }
        wasHidden = step.Hidden;
        // At your back it's only a shimmer; caught out, it's all there.
        var alpha = step.Hidden ? 0.22f + 0.08f * Mathf.Sin(Time.GetTicksMsec() / 120f) : 1f;
        Sprite.Modulate = new Color(1, 1, 1, Mathf.MoveToward(Sprite.Modulate.A, alpha, delta * 4));
        return steered;
    }

    protected override void LoseHp(int amount) => hp = Math.Max(0, hp - amount);

    /// <summary>Can't see the party for a while: it loses track of them and wanders off.</summary>
    public void Blind(float seconds)
    {
        if (IsDown || seconds <= 0) return;
        if (!brain.IsBlind) DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -34 * Def.Scale), "?", new Color("c8d0dc"));
        brain.Blind(seconds);
        Target = null;
    }

    /// <summary>In a battle, whether the blow about to land was rolled as blocked (facing doesn't come into it there).</summary>
    public bool BattleBlock { get; set; }

    /// <summary>A guarding enemy turns aside most of a hit from in front (in a battle, most of one the roll says it blocked).</summary>
    protected override float DamageScale(Hit hit)
    {
        if (InBattle)
        {
            blocked = BattleBlock;
            return (blocked ? GuardedShare : 1) * (brain.Broken ? BattleRules.BrokenDamage : 1);
        }
        var (fx, fy) = Sprite.Facing.Direction();
        var toAttacker = hit.From - GlobalPosition;
        blocked = brain.Blocks(new NVector2(fx, fy), ToCore(toAttacker));
        return blocked ? GuardedShare : 1;
    }

    /// <summary>How much of a blocked hit gets through, damage and poise both.</summary>
    const float GuardedShare = 0.25f;

    /// <summary>A heavy blow (a combo's last swing, a big tech) counts this much more against poise.</summary>
    const float HeavyPoise = 1.5f;

    protected override bool Flinched => flinched;

    protected override void OnHit(Hit hit, int damage)
    {
        var forced = hit.Stuns > HurtStun;
        var poise = hit.Power * (blocked ? GuardedShare : hit.Knockback >= 200 ? HeavyPoise : 1);
        flinched = brain.Hurt(Math.Max(HurtStun, hit.Stuns), poise, forced);
        // Only a stagger knocks it about much; otherwise it leans into the hit and carries on.
        if (!flinched) Knockback *= blocked ? 0.15f : 0.35f;
        if (blocked && hp > 0)
        {
            Sound.Play("block", -3);
            DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -32 * Def.Scale), "GUARD", new Color("b8c4d0"));
        }
        else if (flinched && !forced && hp > 0)
        {
            Sound.Play("stagger", -4);
            DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -32 * Def.Scale), InBattle ? "BROKEN!" : "STAGGER", new Color("ffd070"));
        }
        if (flinched && hp > 0)
        {
            // A stagger cuts any battle strike short.
            if (InBattle) EndStrikeQuietly();
            Staggered?.Invoke(this);
        }
        if (!InBattle && !Frozen && hp > 0) Engaged?.Invoke(this, true);
        if (forced && hp > 0) DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -32 * Def.Scale), "TIED", new Color("e0c080"));
        if (hit.Blinds > 0) Blind(hit.Blinds);
        if (hp > 0) return;

        brain.Down();
        Target = null;
        Defeated?.Invoke(this);
        Hitbox.End();
        notice.Visible = false;
        CollisionLayer = 0;
        CollisionMask = PhysicsLayers.World;
        Hurtbox.SetDeferred(Area2D.PropertyName.Monitorable, false);
        // Knocked over, then gone in a puff.
        Sprite.Down = true;
        var tween = CreateTween();
        tween.TweenInterval(0.45);
        tween.TweenProperty(Sprite, "scale", Sprite.Scale * new Vector2(1.25f, 0.4f), 0.25).SetEase(Tween.EaseType.In);
        tween.Parallel().TweenProperty(Sprite, "modulate:a", 0f, 0.25);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);
}
