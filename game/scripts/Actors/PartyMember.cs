using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Items;
using TallTales.Core.Movement;
using TallTales.Core.Party;
using TallTales.Core.Tactics;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>
/// A party character on the field. The one the player is steering walks, attacks, dodges, talks
/// and helps fallen allies up. The others carry out the <see cref="CompanionOrder"/> their
/// <see cref="CompanionBrain"/> gives them each tick: following the leader's trail, fighting,
/// dodging, falling back, or helping someone up.
/// </summary>
public partial class PartyMember : Combatant
{
    /// <summary>How far ahead of the feet the interact probe reaches, in pixels.</summary>
    const float ProbeReach = 12;

    /// <summary>A follower this close to its spot stops rather than shuffling on the spot.</summary>
    const float Arrived = 1.5f;

    /// <summary>How hard a follower closes the gap to its spot: speed per pixel of distance.</summary>
    const float CatchUp = 14;

    const float DodgeSpeed = 230;
    const double DodgeTime = 0.18;
    const double DodgeCooldown = 0.3;
    const double HurtStun = 0.25;
    const double HurtInvulnerable = 0.9;
    const double HelpTime = 0.6;
    const float HelpUpHp = 0.25f;

    [Export] public float Speed { get; set; } = 88;
    [Export] public float Acceleration { get; set; } = 900;
    [Export] public float Deceleration { get; set; } = 1400;

    /// <summary>Who this is. Set before the member enters the tree.</summary>
    public PartyMemberState State { get; set; } = null!;

    bool controlled;

    /// <summary>Whether the player is steering this character.</summary>
    public bool IsControlled
    {
        get => controlled;
        set
        {
            if (controlled == value) return;
            controlled = value;
            if (value && marker is not null) marker.Flash(1.2);
        }
    }

    /// <summary>Where a follower is heading, set each physics tick by the party.</summary>
    public Vector2 FollowPoint { get; set; }

    /// <summary>What this member does while the player isn't steering them.</summary>
    public CompanionOrder Order { get; private set; } = CompanionOrder.Follow;

    /// <summary>The enemy this member last hit, for companions told to go after the leader's target.</summary>
    public Enemy? LastStruck => lastStruck is not null && IsInstanceValid(lastStruck) && !lastStruck.IsDown ? lastStruck : null;

    public Facing Facing => Sprite.Facing;

    /// <summary>Whether the character is actually covering ground, not just pushing against a wall.</summary>
    public bool IsMoving => GetRealVelocity().LengthSquared() > 4;

    public override int Attack => State.Attack;
    public override int Defense => State.Defense;
    public override bool IsDown => State.IsKnockedOut;
    protected override uint HurtLayer => PhysicsLayers.PartyHurt;
    protected override uint TargetLayer => PhysicsLayers.EnemyHurt;
    protected override Color DamageColor => DamageNumber.Taken;

    /// <summary>Knocked out.</summary>
    public event Action<PartyMember>? Fell;

    /// <summary>Back on their feet.</summary>
    public event Action<PartyMember>? Rose;

    /// <summary>One of their hits landed (a swing or a tech).</summary>
    public event Action<PartyMember>? Struck;

    /// <summary>They were hit.</summary>
    public event Action<PartyMember>? Hurt;

    /// <summary>The swings on the attack button: the full combo, or a single swing in a battle.</summary>
    AttackCombo combo = new(AttackCombo.Basic);
    double dodging, dodgeCooldown, helping;
    Vector2 dodgeDirection;
    PartyMember? helpingUp;
    Enemy? lastStruck;

    /// <summary>A dodge the brain asked for, held briefly in case it can't happen this instant (mid-swing, say).</summary>
    Vector2 dodgeOrder;
    double dodgeOrderFor;
    LeaderMarker marker = null!;
    SwingEffect swing = null!;

    public override void _Ready()
    {
        base._Ready();
        Sprite.Sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(State.Def.Look));
        marker = new LeaderMarker { Position = new Vector2(0, -27) };
        AddChild(marker);
        swing = new SwingEffect();
        AddChild(swing);
        Hitbox.Landed += target =>
        {
            if (target is Enemy enemy) lastStruck = enemy;
            // Plain swings that land build energy back up; techs don't.
            if (casting is null) State.Energy += TechRules.EnergyPerHit;
            HitStop.Freeze(this, IsControlled ? 0.05 : 0.03);
            Struck?.Invoke(this);
        };
    }

    /// <summary>Free to start something new: not knocked out, stunned, dodging, using a tech or helping someone up.</summary>
    bool CanAct => !IsDown && Stunned <= 0 && dodging <= 0 && helping <= 0 && casting is null;

    Vector2 FacingVector => Facing.Direction() is var (x, y) ? new Vector2(x, y) : Vector2.Down;

    static Vector2 MoveInput => Input.GetVector("move_left", "move_right", "move_up", "move_down");

    /// <summary>What a mouse click told the one being steered to do: walk somewhere, or go and attack or talk to something.</summary>
    sealed class MouseOrder
    {
        public List<Vector2> Route = [];
        public Node2D? Target;
        public bool Attack;
        public double Repath;
        public double Stuck;
        public Vector2 LastSpot;
    }

    MouseOrder? mouse;

    /// <summary>Walks along a route of waypoints (from a click on the ground).</summary>
    public void GoTo(List<Vector2> route) => mouse = route.Count == 0 ? null : new MouseOrder { Route = route, LastSpot = GlobalPosition };

    /// <summary>Goes after an enemy and keeps attacking it until it's down (from a click on it).</summary>
    public void Pursue(Enemy enemy) => mouse = new MouseOrder { Target = enemy, Attack = true, LastSpot = GlobalPosition };

    /// <summary>Walks up to someone or something and talks to it or uses it (from a click on it).</summary>
    public void Approach(FieldEntity entity) => mouse = new MouseOrder { Target = entity, LastSpot = GlobalPosition };

    /// <summary>Drops any mouse order.</summary>
    public void StopMouse() => mouse = null;

    /// <summary>
    /// On a map where fights are battles, and not in one: nobody swings or uses a damaging tech;
    /// going at an enemy starts the battle instead.
    /// </summary>
    public bool HoldsFire => BattleDirector.TurnsHere && !InBattle;

    /// <summary>Swings (or carries on the combo) towards a spot, from where they stand; caught in a net, it's a struggle instead.</summary>
    public void SwingAt(Vector2 at)
    {
        mouse = null;
        if (HoldsFire)
        {
            BattleDirector.Challenge(this);
            return;
        }
        if (net is not null && IsInstanceValid(net))
        {
            Struggle();
            return;
        }
        if (!CanAct) return;
        Aim(at);
        OnCombo(combo.Press());
    }

    /// <summary>Whether a mouse order is being carried out.</summary>
    public bool FollowingMouse => mouse is not null;

    /// <summary>Turns to face a point (aiming a tech at the cursor).</summary>
    public void Aim(Vector2 at) => Face(at - GlobalPosition);

    public override void _PhysicsProcess(double delta)
    {
        var dt = (float)delta;
        TickCombat(dt);
        dodgeCooldown = Math.Max(0, dodgeCooldown - dt);
        dodgeOrderFor = Math.Max(0, dodgeOrderFor - dt);
        State.Tick(dt, BattleRules.EnergyPerSecond(InBattle));
        OnCombo(combo.Tick(dt));
        if (!IsControlled && dodgeOrderFor > 0 && TryDodge(dodgeOrder)) dodgeOrderFor = 0;

        if (IsDown || Stunned > 0)
        {
            Velocity = Knockback;
            Slide();
        }
        else if (casting is not null) CastTick(dt);
        else if (helping > 0)
        {
            helping -= dt;
            Velocity = Vector2.Zero;
            if (helping <= 0) FinishHelpingUp();
        }
        else if (dodging > 0)
        {
            dodging -= dt;
            Velocity = dodgeDirection * DodgeSpeed;
            Slide();
            Sprite.Pose(Facing, walking: true);
        }
        else if (combo.IsAttacking)
        {
            // Each swing carries the attacker forward a little until it connects.
            var lunging = combo.Phase is SwingPhase.WindUp or SwingPhase.Active;
            Velocity = lunging ? FacingVector * combo.Current!.Lunge : Vector2.Zero;
            Slide();
            Sprite.Pose(Facing, walking: false);
            // A companion keeps the combo going as far as their tactics say; in a battle, the whole combo.
            if (InBattle ? combo.Step < battleSwings : !IsControlled && Order.Kind == OrderKind.Attack && combo.Step < Order.ComboLength)
                OnCombo(combo.Press());
        }
        else if (InBattle) BattleStand(dt);
        else if (IsControlled) Steer(dt);
        else Obey(dt);
    }

    public override void _Process(double delta)
    {
        // Flicker while invulnerable after a hit; see-through while dodging.
        var blinking = Invulnerable > 0 && dodging <= 0 && !IsDown && Time.GetTicksMsec() / 70 % 2 == 0;
        Sprite.SelfModulate = new Color(1, 1, 1, dodging > 0 ? 0.55f : blinking ? 0.3f : 1);
    }

    void Steer(float delta)
    {
        var input = !Controls.IsLocked ? MoveInput : Vector2.Zero;
        // The keys or stick always win over a click.
        if (input != Vector2.Zero) mouse = null;
        else if (!Controls.IsLocked && mouse is not null) input = MouseSteer(delta);
        var rate = input == Vector2.Zero ? Deceleration : Acceleration;
        Velocity = Velocity.MoveToward(input * Speed, rate * delta);
        Slide();

        var facing = FacingRules.FromMovement(input.X, input.Y, Sprite.Facing);
        Sprite.Pose(facing, walking: input != Vector2.Zero && IsMoving);
    }

    /// <summary>
    /// Which way a mouse order wants to go this tick (length up to 1). On reaching an enemy it
    /// attacks; on reaching someone or something it talks to it or uses it. Gives up if it stops
    /// getting anywhere.
    /// </summary>
    Vector2 MouseSteer(float delta)
    {
        var order = mouse!;
        if (order.Target is { } target)
        {
            if (!IsInstanceValid(target) || !target.IsInsideTree() || target is Enemy { IsDown: true })
            {
                mouse = null;
                return Vector2.Zero;
            }
            var to = target.GlobalPosition - GlobalPosition;
            var reach = target is Enemy enemy ? 16 + 6 * enemy.Def.Scale : ProbeReach + 5;
            if (to.Length() <= reach)
            {
                Velocity = Vector2.Zero;
                Face(to);
                if (order.Attack && HoldsFire)
                {
                    // Where fights are battles, going at an enemy starts one instead.
                    mouse = null;
                    BattleDirector.Challenge(this);
                }
                else if (order.Attack)
                {
                    if (CanAct) OnCombo(combo.Press());
                }
                else
                {
                    mouse = null;
                    if (target is FieldEntity entity && CanAct) entity.Interact(this);
                }
                return Vector2.Zero;
            }
            order.Repath -= delta;
            if (order.Repath <= 0 && Field is { } field)
            {
                order.Route = field.Path(GlobalPosition, target.GlobalPosition);
                order.Repath = 0.35;
            }
        }
        // Getting nowhere (walking into someone, say) for long enough: give up.
        order.Stuck = GlobalPosition.DistanceTo(order.LastSpot) < 0.4f ? order.Stuck + delta : 0;
        order.LastSpot = GlobalPosition;
        if (order.Stuck > 0.5)
        {
            mouse = null;
            return Vector2.Zero;
        }
        while (order.Route.Count > 0 && GlobalPosition.DistanceTo(order.Route[0]) < 3) order.Route.RemoveAt(0);
        if (order.Route.Count == 0)
        {
            if (order.Target is null) mouse = null;
            return Vector2.Zero;
        }
        var way = order.Route[0] - GlobalPosition;
        // Ease in on the last waypoint rather than overshooting it.
        return order.Route.Count == 1 && way.Length() < 12 ? way / 12 : way.Normalized();
    }

    /// <summary>The map this member is on.</summary>
    FieldMap? Field => GetParent()?.GetParent() as FieldMap;

    /// <summary>Takes a new order from the party's brain for this member.</summary>
    public void Command(CompanionOrder order)
    {
        if (order.Kind == OrderKind.Dodge)
        {
            dodgeOrder = new Vector2(order.Point.X, order.Point.Y);
            dodgeOrderFor = 0.3;
            return;
        }
        Order = order;
    }

    /// <summary>Where the current order points, in Godot terms.</summary>
    Vector2 OrderPoint => new(Order.Point.X, Order.Point.Y);

    void Obey(float delta)
    {
        switch (Order.Kind)
        {
            case OrderKind.MoveTo:
                Walk(OrderPoint, delta);
                break;
            // Where fights are battles, the others don't fight until there's one; they keep up.
            case OrderKind.Attack or OrderKind.UseTech when HoldsFire:
                Follow(delta);
                break;
            case OrderKind.Attack:
                Velocity = Velocity.MoveToward(Vector2.Zero, Deceleration * delta);
                Slide();
                Face(OrderPoint - GlobalPosition);
                OnCombo(combo.Press());
                break;
            case OrderKind.UseTech when Order.Tech is { } id:
                Velocity = Vector2.Zero;
                if (TryTech(GameData.Techs[id], OrderPoint) != TechReadiness.Ready) Follow(delta);
                break;
            case OrderKind.HelpUp when GlobalPosition.DistanceTo(OrderPoint) <= ProbeReach + 4:
                Velocity = Vector2.Zero;
                Face(OrderPoint - GlobalPosition);
                TryHelpUp();
                break;
            case OrderKind.HelpUp:
                // Walk up to them from whichever side is nearer.
                var side = GlobalPosition - OrderPoint;
                Walk(OrderPoint + (side == Vector2.Zero ? Vector2.Up : side.Normalized()) * ProbeReach, delta);
                break;
            default:
                Follow(delta);
                break;
        }
    }

    /// <summary>Walks straight to a point at full speed, stopping on it.</summary>
    void Walk(Vector2 point, float delta, float pace = 1)
    {
        var toward = point - GlobalPosition;
        var distance = toward.Length();
        var wanted = distance < Arrived ? Vector2.Zero : toward / distance * Mathf.Min(Speed * pace, distance * CatchUp);
        Velocity = Velocity.MoveToward(wanted, (wanted == Vector2.Zero ? Deceleration : Acceleration * 2) * delta);
        Slide();
        var moving = Velocity.LengthSquared() > 100;
        if (moving) Sprite.Pose(FacingRules.FromMovement(Velocity.X, Velocity.Y, Sprite.Facing), walking: IsMoving);
        else Sprite.Pose(Sprite.Facing, walking: false);
    }

    void Face(Vector2 direction)
    {
        if (direction != Vector2.Zero) Sprite.Pose(FacingRules.Toward(direction.X, direction.Y), walking: false);
    }

    void Follow(float delta)
    {
        var toward = FollowPoint - GlobalPosition;
        var distance = toward.Length();
        // Slow down on the way in rather than overshooting, and run a little faster than the
        // leader to catch up after a corner.
        var wanted = distance < Arrived ? Vector2.Zero : toward / distance * Mathf.Min(Speed * 1.3f, distance * CatchUp);
        var rate = wanted == Vector2.Zero ? Deceleration : Acceleration * 2;
        Velocity = Velocity.MoveToward(wanted, rate * delta);
        Slide();

        var moving = Velocity.LengthSquared() > 100;
        var facing = moving ? FacingRules.FromMovement(Velocity.X, Velocity.Y, Sprite.Facing) : Sprite.Facing;
        Sprite.Pose(facing, walking: moving && IsMoving);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsControlled || Controls.IsLocked || IsDown) return;

        if (e.IsActionPressed("attack") || e.IsActionPressed("dodge")) mouse = null;
        if (net is not null && IsInstanceValid(net) && (e.IsActionPressed("attack") || e.IsActionPressed("dodge")))
        {
            // Thrashing about in the net works it loose sooner.
            Struggle();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (e.IsActionPressed("attack"))
        {
            if (HoldsFire) BattleDirector.Challenge(this);
            else if (CanAct) OnCombo(combo.Press());
            GetViewport().SetInputAsHandled();
        }
        else if (e.IsActionPressed("dodge"))
        {
            TryDodge(MoveInput);
            GetViewport().SetInputAsHandled();
        }
        else if (e.IsActionPressed("interact") && CanAct && !combo.IsAttacking)
        {
            if (TryHelpUp() || TryInteract()) GetViewport().SetInputAsHandled();
        }
    }

    void OnCombo(ComboEvent events)
    {
        if (events.HasFlag(ComboEvent.HitEnded)) Hitbox.End();
        if (events.HasFlag(ComboEvent.SwingStarted) && IsControlled && mouse is null)
        {
            // Each swing can be aimed with the stick.
            var aim = MoveInput;
            if (aim != Vector2.Zero) Sprite.Pose(FacingRules.FromMovement(aim.X, aim.Y, Facing), walking: false);
        }
        if (events.HasFlag(ComboEvent.SwingStarted) && combo.Current is { } swingStep)
            Sprite.Perform(Act.Attack, swingStep.Duration);
        if (events.HasFlag(ComboEvent.HitStarted) && combo.Current is { } step)
        {
            var heavy = combo.Step == combo.Steps.Count;
            // In a battle the blow's already been decided; the swing only shows it.
            if (!InBattle)
            {
                var (shape, at) = SwingArea(FacingVector, heavy);
                Hitbox.Begin(shape, at, () => new Hit(step.Power, Attack, step.Knockback, GlobalPosition));
            }
            swing.Play(FacingVector, step.Active + 0.12, heavy);
        }
    }

    /// <summary>The area a swing covers: in front (any of the eight ways), about chest height, a little bigger for the heavy swing.</summary>
    static (Shape2D Shape, Transform2D At) SwingArea(Vector2 direction, bool heavy)
    {
        // Wide across the way the character faces, shallower along it.
        var across = heavy ? 24f : 20f;
        var along = heavy ? 18f : 14f;
        var centre = new Vector2(0, -7) + direction * (heavy ? 13 : 11);
        return (new RectangleShape2D { Size = new Vector2(along, across) }, new Transform2D(direction.Angle(), centre));
    }

    /// <summary>Dashes in <paramref name="direction"/> (or the way they face, for none) if free to.</summary>
    /// <returns>Whether they dodged.</returns>
    bool TryDodge(Vector2 direction)
    {
        if (!CanAct || dodgeCooldown > 0) return false;
        if (combo.IsAttacking && combo.Phase != SwingPhase.Recover) return false;
        OnCombo(combo.Cancel());
        Sprite.Release();
        dodgeDirection = direction != Vector2.Zero ? direction.Normalized() : FacingVector;
        Sprite.Pose(FacingRules.FromMovement(dodgeDirection.X, dodgeDirection.Y, Facing), walking: true);
        dodging = DodgeTime;
        Invulnerable = Math.Max(Invulnerable, DodgeTime + 0.04);
        dodgeCooldown = DodgeTime + DodgeCooldown;
        return true;
    }

    protected override void LoseHp(int amount) => State.Hp -= amount;

    /// <summary>Enemies hit as hard as the difficulty says; half that against someone guarding in a battle.</summary>
    protected override float DamageScale(Hit hit) => Settings.Rules.EnemyDamage * (Guarding ? 0.5f : 1);

    /// <summary>Braced in a battle until their next turn: hits do half.</summary>
    public bool Guarding { get; set; }

    protected override void OnHit(Hit hit, int damage)
    {
        // A hit breaks off a tech; the energy is gone.
        EndCast();
        OnCombo(combo.Cancel());
        dodging = 0;
        helping = 0;
        helpingUp = null;
        Stunned = Math.Max(HurtStun, hit.Stuns);
        // In a battle blows are decided one at a time, so nothing should glance off a moment later.
        Invulnerable = InBattle ? 0 : HurtInvulnerable;
        if (hit.Stuns > HurtStun && !State.IsKnockedOut) Netted(hit.Stuns);
        HitStop.Freeze(this, 0.07);
        Hurt?.Invoke(this);
        if (!State.IsKnockedOut) return;
        Invulnerable = 0;
        Sprite.Down = true;
        Fell?.Invoke(this);
    }

    /// <summary>Gets a knocked-out member back up with part of their HP.</summary>
    public void HelpUp(float fraction)
    {
        if (!State.Revive(fraction)) return;
        StandUp();
        DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -20), $"+{State.Hp}", DamageNumber.Healed);
    }

    /// <summary>Uses an item on this member: getting them up if it revives, then healing and restoring energy.</summary>
    public ItemResult UseItem(ItemDef item)
    {
        var wasDown = State.IsKnockedOut;
        var result = ItemRules.Use(item, State);
        if (!result.Used) return result;
        if (wasDown) StandUp();
        var at = GlobalPosition + new Vector2(0, -20);
        if (result.Healed > 0) DamageNumber.Spawn(GetParent(), at, $"+{result.Healed}", DamageNumber.Healed);
        if (result.Energy > 0) DamageNumber.Spawn(GetParent(), at + new Vector2(0, -9), $"+{result.Energy} EN", new Color("8ccff0"));
        Sprite.Flash(0.08);
        return result;
    }

    /// <summary>A flash and a word over their head on reaching a new level.</summary>
    public void CelebrateLevel()
    {
        Sprite.Flash(0.2);
        DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -28), "LEVEL UP!", Ui.Accent);
    }

    /// <summary>Full HP and energy, back on their feet if down.</summary>
    public void Restore()
    {
        var wasDown = State.IsKnockedOut;
        State.Restore();
        if (wasDown) StandUp();
    }

    /// <summary>The net over them, while they're caught in one.</summary>
    NetWrap? net;

    /// <summary>Caught in a thrown net: held still for a while, unless they struggle free.</summary>
    void Netted(double seconds)
    {
        if (net is not null && IsInstanceValid(net)) net.QueueFree();
        net = new NetWrap { Seconds = seconds };
        AddChild(net);
        DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -32), "NETTED", new Color("e0d0a0"));
    }

    void Struggle()
    {
        const double Each = 0.22;
        Stunned = Math.Max(0, Stunned - Each);
        net!.Seconds -= Each;
        net.Shake();
        if (Stunned <= 0) net.QueueFree();
    }

    void StandUp()
    {
        Sprite.Down = false;
        Stunned = 0;
        Knockback = Vector2.Zero;
        Invulnerable = 1;
        Rose?.Invoke(this);
    }

    // ---- Battles (see BattleDirector) -----------------------------------------------------------

    /// <summary>In a battle: they only move and act when the battle says.</summary>
    public bool InBattle { get; private set; }

    /// <summary>Where they're walking to in a battle; null to stand.</summary>
    public Vector2? BattleGoal
    {
        get => route.Goal;
        set => route.Set(value, GlobalPosition, Field);
    }

    readonly BattleRoute route = new();

    /// <summary>What they face while they stand in a battle.</summary>
    public Vector2? BattleLook { get; set; }

    /// <summary>How many swings of the combo to carry through in a battle attack.</summary>
    int battleSwings;

    /// <summary>Close enough to where they're walking to.</summary>
    public bool AtGoal => route.Done;

    /// <summary>Swinging, using a tech, reeling or caught in a net: not ready to do anything else.</summary>
    public bool Busy => combo.IsAttacking || casting is not null || Stunned > 0 || dodging > 0 || helping > 0;

    /// <summary>Their turn: the marker over their head shows whose.</summary>
    public void Spotlight() => marker.Flash(1.0);

    public void JoinBattle()
    {
        InBattle = true;
        mouse = null;
        BattleGoal = null;
        dodgeOrderFor = 0;
        OnCombo(combo.Cancel());
        // A turn is one action: one swing, not the whole combo.
        combo = new AttackCombo(AttackCombo.Single);
    }

    public void LeaveBattle()
    {
        InBattle = false;
        OnCombo(combo.Cancel());
        combo = new AttackCombo(AttackCombo.Basic);
        Guarding = false;
        BattleGoal = null;
        BattleLook = null;
        Order = CompanionOrder.Follow;
        FollowPoint = GlobalPosition;
    }

    /// <summary>The swing is at the point where it lands (a battle applies its blow then).</summary>
    public bool Striking => combo.Phase == SwingPhase.Active;

    /// <summary>A tech's effect is going off (a battle applies its blows then).</summary>
    public bool TechLive => casting is not null && castLive;

    /// <summary>The way they face, as a unit vector.</summary>
    public Vector2 FacingWay => FacingVector;

    /// <summary>
    /// A blow of theirs landed on <paramref name="enemy"/> in a battle (where blows are decided, not
    /// found by touching): it counts as theirs for the legend gauge, and a plain swing gives energy.
    /// </summary>
    public void CreditHit(Enemy enemy, bool swing)
    {
        lastStruck = enemy;
        if (swing) State.Energy += TechRules.EnergyPerHit;
        HitStop.Freeze(this, 0.05);
        Struck?.Invoke(this);
    }

    /// <summary>A quick step aside, showing a dodge a battle has already decided.</summary>
    public void Sidestep(Vector2 away)
    {
        if (IsDown) return;
        dodgeDirection = away == Vector2.Zero ? Vector2.Left : away.Normalized();
        dodging = DodgeTime;
        Sprite.Pose(FacingRules.FromMovement(dodgeDirection.X, dodgeDirection.Y, Facing), walking: true);
    }

    /// <summary>One swing at whatever they face (they've walked up to it first).</summary>
    public void BattleAttack(Vector2 at)
    {
        if (!CanAct) return;
        Aim(at);
        battleSwings = 1;
        OnCombo(combo.Press());
    }

    void BattleStand(float delta)
    {
        if (route.Next(GlobalPosition, delta) is { } next)
        {
            Walk(next, delta, BattleRules.MoveScale);
            return;
        }
        Velocity = Velocity.MoveToward(Vector2.Zero, Deceleration * delta);
        Slide();
        if (BattleLook is { } at) Face(at - GlobalPosition);
    }

    /// <summary>Puts the character down at a spot, standing still and facing a direction.</summary>
    public void Place(Vector2 position, Facing facing)
    {
        mouse = null;
        Position = position;
        FollowPoint = position;
        Order = CompanionOrder.Follow;
        dodgeOrderFor = 0;
        EndCast();
        Velocity = Vector2.Zero;
        Knockback = Vector2.Zero;
        OnCombo(combo.Cancel());
        dodging = 0;
        helping = 0;
        ResetPhysicsInterpolation();
        Sprite.Pose(facing, walking: false);
    }

    bool TryHelpUp()
    {
        foreach (var body in Probe(PhysicsLayers.Party))
        {
            if (body is not PartyMember { IsDown: true } ally || ally == this) continue;
            helpingUp = ally;
            helping = HelpTime;
            return true;
        }
        return false;
    }

    void FinishHelpingUp()
    {
        if (helpingUp is { } ally && IsInstanceValid(ally)) ally.HelpUp(HelpUpHp);
        helpingUp = null;
    }

    bool TryInteract()
    {
        foreach (var body in Probe(PhysicsLayers.Props))
        {
            if (body is not FieldEntity entity) continue;
            entity.Interact(this);
            return true;
        }
        // Nobody to talk to: maybe a door, and a shut one says so.
        return Field?.TryDoor(GlobalPosition + FacingVector * ProbeReach) ?? false;
    }

    /// <summary>Bodies on <paramref name="layer"/> just in front of the character's feet.</summary>
    IEnumerable<GodotObject> Probe(uint layer)
    {
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = 6 },
            Transform = new Transform2D(0, GlobalPosition + FacingVector * ProbeReach + new Vector2(0, -3)),
            CollisionMask = layer,
            CollideWithBodies = true,
            Exclude = new Godot.Collections.Array<Rid> { GetRid() },
        };
        return GetWorld2D().DirectSpaceState.IntersectShape(query, 4).Select(hit => hit["collider"].As<GodotObject>()).ToList();
    }
}
