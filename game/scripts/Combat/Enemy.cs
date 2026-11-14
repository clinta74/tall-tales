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

    /// <summary>The party member it's going after, if any.</summary>
    public PartyMember? Target { get; private set; }

    public int Hp => hp;

    /// <summary>How the party's companions see it.</summary>
    public EnemyView View => new(GetInstanceId(), ToCore(GlobalPosition), hp, Def.MaxHp, mood == EnemyMood.WindUp, Target?.State.Id);

    public override int Attack => Def.Attack;
    public override int Defense => Def.Defense;
    public override bool IsDown => hp <= 0;
    protected override uint HurtLayer => PhysicsLayers.EnemyHurt;
    protected override uint TargetLayer => PhysicsLayers.PartyHurt;
    protected override Color DamageColor => DamageNumber.Dealt;

    EnemyBrain brain = null!;
    EnemyMood mood;
    NoticeMark notice = null!;
    int hp;

    public override void _Ready()
    {
        base._Ready();
        hp = Def.MaxHp;
        // Everything scales together: sprite, shadow, feet, hurtbox and hitbox.
        Scale = Vector2.One * Def.Scale;
        brain = new EnemyBrain(Def, new Random((int)GetInstanceId()));
        Sprite.Sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(Def.Look));
        notice = new NoticeMark { Position = new Vector2(0, -22) };
        notice.Scale = Vector2.One / Def.Scale;
        AddChild(notice);
        Hitbox.Landed += target =>
        {
            // Bounce off whoever it hit rather than charging on through them.
            brain.Landed();
            var away = GlobalPosition - target.GlobalPosition;
            Knockback = (away == Vector2.Zero ? Vector2.Up : away.Normalized()) * 90;
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        TickCombat(dt);
        if (IsDown)
        {
            // Sliding to a stop, knocked flying by the last hit.
            Velocity = Knockback;
            MoveAndSlide();
            return;
        }

        var target = Targets().Where(m => !m.IsDown && m.IsInsideTree()).MinBy(m => m.GlobalPosition.DistanceSquaredTo(GlobalPosition));
        var intent = brain.Think(new Senses(ToCore(GlobalPosition), ToCore(Home), target is null ? null : ToCore(target.GlobalPosition)), dt);
        // Only counts as after someone once it has noticed them.
        Target = intent.Mood is EnemyMood.Idle or EnemyMood.Wander ? null : target;
        if (intent.Mood != mood) Changed(mood, intent);

        var velocity = new Vector2(intent.Velocity.X, intent.Velocity.Y);
        Velocity = velocity + Knockback;
        MoveAndSlide();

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
                break;
            case EnemyMood.Notice:
                notice.Flash(0.6);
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

    protected override void LoseHp(int amount) => hp = Math.Max(0, hp - amount);

    protected override void OnHit(Hit hit, int damage)
    {
        brain.Hurt(HurtStun);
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
