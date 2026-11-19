using Godot;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Movement;
using TallTales.Core.Options;
using TallTales.Core.Party;
using TallTales.Core.Tactics;
using TallTales.Core.Techs;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>
/// Puts the <see cref="PartyRoster"/> on the field: one body per member, the leader's trail, and
/// a spot on it for each follower. Switch next/previous hands control to another active member
/// and the camera glides over to them; so does the leader being knocked out. With everyone
/// down, <see cref="Wiped"/> is raised.
/// </summary>
public partial class PartyController : Node
{
    /// <summary>Spacing between members along the trail while the leader walks.</summary>
    const float WalkingGap = 18;

    /// <summary>Spacing once the leader has stopped, so the party closes up around them.</summary>
    const float StandingGap = 12;

    /// <summary>How long the leader has to stand still before the party closes up.</summary>
    const double SettleDelay = 0.25;

    /// <summary>A follower stuck this far from its spot for <see cref="StuckTime"/> is put back on the trail.</summary>
    const float StuckDistance = 56;

    const double StuckTime = 1.0;

    static readonly PackedScene MemberScene = GD.Load<PackedScene>("res://scenes/actors/party/party_member.tscn");

    public PartyRoster Roster { get; private set; } = null!;

    /// <summary>The party's legend gauge, filled by fighting.</summary>
    public LegendGauge Gauge { get; } = new();

    /// <summary>The party's pack and money.</summary>
    public Inventory Pack { get; private set; } = new();

    /// <summary>The enemies on the current map still standing, for companions to size up.</summary>
    public Func<IEnumerable<Enemy>> Enemies { get; set; } = () => [];

    /// <summary>Raised when someone joins, falls or gets up, or the leader changes.</summary>
    public event Action? Changed;

    /// <summary>Tells the HUD and menus that something about the party changed (HP from outside a fight, say).</summary>
    public void NotifyChanged() => Changed?.Invoke();

    /// <summary>Everyone on the field has been knocked out.</summary>
    public event Action? Wiped;

    readonly Dictionary<string, PartyMember> bodies = new();
    readonly Dictionary<string, double> stuckFor = new();
    readonly Dictionary<string, CompanionBrain> brains = new();
    readonly Random random = new();
    readonly Trail trail = new(step: 2, maxLength: 160);
    PartyCamera camera = null!;
    float gap = WalkingGap;
    double standingFor;

    public PartyMember Leader => bodies[Roster.Leader.Id];

    /// <summary>A battle on the map is under way (see <see cref="BattleDirector"/>).</summary>
    public bool InBattle { get; set; }

    /// <summary>The bodies of the members on the field, in party order.</summary>
    public IEnumerable<PartyMember> OnField => Roster.Active.Select(m => bodies[m.Id]);

    public void Start(CharacterDef lead, PartyCamera partyCamera)
    {
        camera = partyCamera;
        Roster = new PartyRoster(lead);
        Outfit(Roster.Leader);
        Body(Roster.Leader).IsControlled = true;
        camera.Target = Leader;
    }

    /// <summary>Takes every member off the map they were on, ready for another.</summary>
    public void LeaveMap()
    {
        foreach (var body in bodies.Values) body.GetParent()?.RemoveChild(body);
    }

    /// <summary>Puts the whole active party on a map, stacked on a spot; they spread out as the leader walks off.</summary>
    public void Arrive(Node2D actors, Vector2 at, Facing facing)
    {
        foreach (var body in OnField)
        {
            actors.AddChild(body);
            body.Place(at, facing);
        }
        trail.Reset([ToCore(at)]);
        gap = StandingGap;
    }

    /// <summary>Moves everyone on the field to a spot on the same map, stacked like on arrival.</summary>
    public void Teleport(Vector2 at, Facing facing)
    {
        foreach (var body in OnField) body.Place(at, facing);
        trail.Reset([ToCore(at)]);
        gap = StandingGap;
    }

    /// <summary>Adds a character to the party, standing at a spot on the current map if they go onto the field.</summary>
    public JoinResult Join(CharacterDef character, Node2D actors, Vector2 at, Facing facing)
    {
        var result = Roster.Join(character);
        if (result != JoinResult.AlreadyMember) Outfit(Roster[character.Id]);
        if (result == JoinResult.Active)
        {
            var body = Body(Roster[character.Id]);
            actors.AddChild(body);
            body.Place(at, facing);
            ReformTrail();
        }
        if (result != JoinResult.AlreadyMember) Changed?.Invoke();
        return result;
    }

    /// <summary>A tech in someone's menu and whether it can be used right now.</summary>
    public readonly record struct TechChoice(TechDef Tech, TechReadiness Readiness, string? Reason);

    /// <summary>A member's own techs, then the combos they can do with whoever else is on the field.</summary>
    public IReadOnlyList<TechChoice> TechChoices(PartyMember user)
    {
        var state = user.State;
        var own = state.Techs.Select(id => GameData.Techs[id])
            .Select(t => Choice(t, TechRules.Check(state, t), state.CooldownLeft(t.Id), null));
        var combos = GameData.Techs.CombosFor(state.Id)
            .Where(c => c.Users.All(Roster.Has))
            .Select(c =>
            {
                var partner = Partner(user, c);
                var readiness = TechRules.CheckCombo(state, partner?.State, c, partner is null ? float.MaxValue : partner.GlobalPosition.DistanceTo(user.GlobalPosition));
                var partnerName = GameData.Characters[c.Users.First(u => u != state.Id)].Name;
                return Choice(c, readiness, state.CooldownLeft(c.Id), partnerName);
            });
        return own.Concat(combos).ToList();

        static TechChoice Choice(TechDef tech, TechReadiness readiness, float cooldown, string? partner) =>
            new(tech, readiness, TechRules.Describe(readiness, cooldown, partner));
    }

    /// <summary>A tech picked while its user was busy (stunned, mid-swing), used as soon as they're free.</summary>
    (PartyMember User, TechDef Tech, double For)? pendingTech;

    /// <summary>Uses a tech now if the user is free, or as soon as they are within half a second.</summary>
    public void QueueTech(PartyMember user, TechDef tech)
    {
        if (user.CanStartTech) UseTech(user, tech);
        else pendingTech = (user, tech, 0.6);
    }

    /// <summary>Uses a tech (paying for it), with the partner joining in for a combo.</summary>
    public TechReadiness UseTech(PartyMember user, TechDef tech)
    {
        var aim = user.GlobalPosition + FacingStep(user) * 16;
        if (!tech.IsCombo) return user.TryTech(tech, aim);
        if (user.HoldsFire && tech.Effect == TechEffect.Damage)
        {
            BattleDirector.Challenge(user);
            return TechReadiness.NoPartner;
        }

        var partner = Partner(user, tech);
        var readiness = TechRules.CheckCombo(user.State, partner?.State, tech, partner is null ? float.MaxValue : partner.GlobalPosition.DistanceTo(user.GlobalPosition));
        if (readiness != TechReadiness.Ready || !user.CanStartTech) return readiness;
        TechRules.Spend(user.State, tech);
        TechRules.Spend(partner!.State, tech);
        user.Cast(tech, partner.GlobalPosition, partner, leads: true);
        partner.Cast(tech, user.GlobalPosition, user, leads: false);
        return readiness;
    }

    /// <summary>The other half of a combo, if they're on the field.</summary>
    public PartyMember? Partner(PartyMember user, TechDef combo)
    {
        var id = combo.Users.FirstOrDefault(u => u != user.State.Id);
        return OnField.FirstOrDefault(b => b.State.Id == id);
    }

    static Vector2 FacingStep(PartyMember member) => member.Facing.Direction() is var (x, y) ? new Vector2(x, y) : Vector2.Down;

    /// <summary>A companion's techs as their brain weighs them.</summary>
    TechKit Kit(PartyMember body)
    {
        var state = body.State;
        var techs = state.Techs.Select(id => GameData.Techs[id])
            .Select(t => new TechOption(t, body.CanStartTech && TechRules.Check(state, t) == TechReadiness.Ready))
            .ToList();
        var reserve = GameData.Techs.CombosFor(state.Id).Where(c => c.Users.All(Roster.Has)).Select(c => c.Cost).DefaultIfEmpty(0).Max();
        return new TechKit(state.Energy, state.MaxEnergy, reserve, techs);
    }

    public bool Switch(int step)
    {
        var from = Leader;
        if (!Roster.SwitchLeader(step)) return false;
        HandOver(from);
        return true;
    }

    /// <summary>Puts on the gear a character joins with, and tops them up to match.</summary>
    static void Outfit(PartyMemberState member)
    {
        foreach (var id in member.Def.Starts.Where(GameData.Items.Contains)) member.Equip(GameData.Items[id]);
        member.Restore();
    }

    /// <summary>
    /// Shares XP out to everyone on the field still standing; from an enemy of
    /// <paramref name="enemyLevel"/>, each gets what it's worth to them (<see cref="Leveling.XpFrom"/>).
    /// </summary>
    /// <returns>Who levelled up.</returns>
    public IReadOnlyList<PartyMember> GainXp(int xp, int? enemyLevel = null)
    {
        var levelled = OnField
            .Where(b => !b.IsDown && b.State.GainXp(enemyLevel is { } level ? Leveling.XpFrom(xp, b.State.Level, level) : xp) > 0)
            .ToList();
        if (levelled.Count > 0) Changed?.Invoke();
        return levelled;
    }

    /// <summary>The body of a member, if they're on the field.</summary>
    public PartyMember? BodyOf(PartyMemberState member) => bodies.TryGetValue(member.Id, out var body) && Roster.Active.Contains(member) ? body : null;

    /// <summary>Uses an item from the pack on a member, on the field or not.</summary>
    public ItemResult UseItem(ItemDef item, PartyMemberState target)
    {
        if (Pack.Count(item.Id) == 0) return new ItemResult(false, Why: "none left");
        var result = BodyOf(target) is { } body ? body.UseItem(item) : ItemRules.Use(item, target);
        if (result.Used)
        {
            Pack.Remove(item.Id);
            Changed?.Invoke();
        }
        return result;
    }

    /// <summary>Swaps in a party, pack and gauge from a save. The party is off every map until it next arrives.</summary>
    /// <summary>Frees party members that never made it onto a map (quitting during the opening, say).</summary>
    public override void _ExitTree()
    {
        foreach (var body in bodies.Values.Where(b => IsInstanceValid(b) && !b.IsInsideTree())) body.Free();
    }

    /// <summary>Gives the lead the name the player chose.</summary>
    public void RenameLead(string name)
    {
        Roster[CharacterBook.LeadId].Rename(name);
        Changed?.Invoke();
    }

    public void Load(PartyRoster roster, Inventory pack, int gauge)
    {
        LeaveMap();
        foreach (var body in bodies.Values) body.QueueFree();
        bodies.Clear();
        brains.Clear();
        stuckFor.Clear();
        pendingTech = null;
        Roster = roster;
        Pack = pack;
        Gauge.Value = gauge;
        foreach (var member in Roster.Active) Body(member);
        Leader.IsControlled = true;
        camera.Target = Leader;
        Changed?.Invoke();
    }

    /// <summary>Everyone on the field back on their feet at full HP and energy.</summary>
    public void RestoreAll()
    {
        foreach (var body in OnField) body.Restore();
        Changed?.Invoke();
    }

    /// <summary>Control moves from <paramref name="from"/> to the roster's new leader.</summary>
    void HandOver(PartyMember from)
    {
        from.IsControlled = false;
        Leader.IsControlled = true;
        camera.Target = Leader;
        ReformTrail();
        Changed?.Invoke();
    }

    void OnFell(PartyMember member)
    {
        if (member.State == Roster.Leader && Roster.PassLeadIfDown()) HandOver(member);
        else Changed?.Invoke();
        if (Roster.IsWiped) Wiped?.Invoke();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Roster is null || Controls.IsLocked || GetTree().Paused) return;
        var step = e.IsActionPressed("switch_next") ? 1 : e.IsActionPressed("switch_prev") ? -1 : 0;
        if (step != 0 && Switch(step)) GetViewport().SetInputAsHandled();
        else if (e is InputEventMouseButton { Pressed: true } click && Mouse(click)) GetViewport().SetInputAsHandled();
        else if (e is InputEventMouseButton { Pressed: false } up && Settings.ChoiceOf(up.ButtonIndex) == Settings.Mouse[MouseUse.Move]) holding = false;
    }

    // ---- The mouse -------------------------------------------------------------------------------

    /// <summary>The tech each member has picked with the mouse wheel, by member id.</summary>
    readonly Dictionary<string, string> picked = new();

    /// <summary>Held down on the ground: the leader keeps walking towards the pointer.</summary>
    bool holding;
    double holdRepath;

    /// <summary>The tech the mouse wheel has picked for a member (their first, until they pick another).</summary>
    public TechChoice? PickedTech(PartyMember member)
    {
        var choices = TechChoices(member);
        if (choices.Count == 0) return null;
        return choices.FirstOrDefault(c => picked.GetValueOrDefault(member.State.Id) == c.Tech.Id) is { Tech: not null } found ? found : choices[0];
    }

    /// <summary>
    /// Does whatever the options give that button (see <see cref="Settings.Mouse"/>); by default left
    /// walks there (or goes to attack or talk to what's there), right attacks, middle uses the picked
    /// tech at the pointer, and the wheel picks a tech.
    /// </summary>
    bool Mouse(InputEventMouseButton click)
    {
        var leader = Leader;
        if (leader.IsDown || !leader.IsInsideTree()) return false;
        // Where the click landed in the world (from the click itself, so scripted clicks work too).
        var at = leader.GetCanvasTransform().AffineInverse() * click.Position;
        switch (Settings.Mouse.UseOf(Settings.ChoiceOf(click.ButtonIndex)))
        {
            case MouseUse.Move:
                if (EnemyAt(at) is { } enemy)
                {
                    leader.Pursue(enemy);
                    ClickMark.Show(leader.GetParent(), enemy.GlobalPosition, ClickMark.Kind.Attack);
                }
                else if (EntityAt(at, leader) is { } entity)
                {
                    leader.Approach(entity);
                    ClickMark.Show(leader.GetParent(), entity.GlobalPosition, ClickMark.Kind.Talk);
                }
                else
                {
                    WalkLeaderTo(at);
                    ClickMark.Show(leader.GetParent(), at, ClickMark.Kind.Walk);
                    holding = Settings.ButtonOf(Settings.Mouse[MouseUse.Move]) != MouseButton.None;
                    holdRepath = 0.25;
                }
                return true;
            case MouseUse.Attack:
                if (EnemyAt(at) is { } foe)
                {
                    leader.Pursue(foe);
                    ClickMark.Show(leader.GetParent(), foe.GlobalPosition, ClickMark.Kind.Attack);
                }
                else leader.SwingAt(at);
                return true;
            case MouseUse.PickTech:
                var choices = TechChoices(leader);
                if (choices.Count == 0) return true;
                var now = choices.ToList().FindIndex(c => c.Tech.Id == PickedTech(leader)?.Tech.Id);
                var next = (now + (click.ButtonIndex == MouseButton.WheelUp ? -1 : 1) + choices.Count) % choices.Count;
                picked[leader.State.Id] = choices[next].Tech.Id;
                Sound.Play("move");
                Changed?.Invoke();
                return true;
            case MouseUse.Tech:
                if (PickedTech(leader) is not { } choice) return true;
                leader.StopMouse();
                leader.Aim(at);
                QueueTech(leader, choice.Tech);
                return true;
        }
        return false;
    }

    void WalkLeaderTo(Vector2 at)
    {
        if (Leader.GetParent()?.GetParent() is FieldMap field) Leader.GoTo(field.Path(Leader.GlobalPosition, at));
    }

    /// <summary>An enemy (still up) under the pointer, judged by its body rather than its feet.</summary>
    public Enemy? EnemyAt(Vector2 at) =>
        Enemies().Where(e => IsInstanceValid(e) && !e.IsDown)
            .Select(e => (Enemy: e, Distance: (e.GlobalPosition + new Vector2(0, -8 * e.Def.Scale)).DistanceTo(at), Reach: 11 * e.Def.Scale + 4))
            .Where(c => c.Distance <= c.Reach).OrderBy(c => c.Distance).Select(c => c.Enemy).FirstOrDefault();

    /// <summary>Someone or something to talk to or use under the pointer.</summary>
    static FieldEntity? EntityAt(Vector2 at, PartyMember leader) =>
        leader.GetParent()?.GetChildren().OfType<FieldEntity>()
            .Select(e => (Entity: e, Distance: (e.GlobalPosition + new Vector2(0, -8 * e.Data.Scale)).DistanceTo(at)))
            .Where(c => c.Distance <= 12 * c.Entity.Data.Scale + 2).OrderBy(c => c.Distance).Select(c => c.Entity).FirstOrDefault();

    public override void _PhysicsProcess(double delta)
    {
        if (Roster is null || !Leader.IsInsideTree()) return;

        // Holding the button down on the ground: keep walking at the pointer.
        if (holding && Settings.ButtonOf(Settings.Mouse[MouseUse.Move]) is var held && (held == MouseButton.None || !Input.IsMouseButtonPressed(held))) holding = false;
        if (holding && !Controls.IsLocked && (holdRepath -= delta) <= 0)
        {
            holdRepath = 0.2;
            WalkLeaderTo(Leader.GetGlobalMousePosition());
        }

        if (pendingTech is { } pending)
        {
            pendingTech = pending.For > delta ? pending with { For = pending.For - delta } : null;
            if (!pending.User.IsDown && pending.User.CanStartTech)
            {
                UseTech(pending.User, pending.Tech);
                pendingTech = null;
            }
        }

        // In a battle everyone does as the battle says.
        if (InBattle) return;

        trail.Record(ToCore(Leader.GlobalPosition));
        standingFor = Leader.IsMoving ? 0 : standingFor + delta;
        var targetGap = standingFor > SettleDelay ? StandingGap : WalkingGap;
        gap = Mathf.MoveToward(gap, targetGap, 40 * (float)delta);

        // Anyone knocked out stays where they fell; the rest close up the line.
        var followers = Roster.Followers.Where(m => !m.IsKnockedOut).ToList();
        var situation = Situation();
        for (var i = 0; i < followers.Count; i++)
        {
            var body = bodies[followers[i].Id];
            var spot = ToGodot(trail.PointBehind(gap * (i + 1)));
            body.FollowPoint = spot;
            var brain = brains.TryGetValue(body.State.Id, out var b) ? b : brains[body.State.Id] = new CompanionBrain(random);
            body.Command(BattleDirector.TurnsHere ? CompanionOrder.Follow : brain.Decide(situation with { Self = View(body) }, body.State.Tactics, Kit(body)));
            if (body.Order.Kind == OrderKind.Follow) Unstick(body, spot, delta);
        }
    }

    /// <summary>
    /// Lays a fresh trail through where everyone is standing, in the order they now follow, so
    /// nobody has to cross the party to get to their spot after a switch or a join.
    /// </summary>
    public void ReformTrail()
    {
        var path = Roster.Followers.Where(m => !m.IsKnockedOut).Reverse().Select(m => bodies[m.Id]).Where(b => b.IsInsideTree())
            .Select(b => ToCore(b.GlobalPosition)).Append(ToCore(Leader.GlobalPosition));
        trail.Reset(path);
        standingFor = 0;
        gap = WalkingGap;
    }

    /// <summary>The fight as the companions see it; each one fills in <see cref="Situation.Self"/>.</summary>
    Situation Situation()
    {
        var leader = View(Leader);
        var allies = OnField.Select(View).ToList();
        var enemies = Enemies().Where(e => IsInstanceValid(e) && !e.IsDown).Select(e => e.View).ToList();
        return new Situation(leader, leader, allies, enemies, Leader.LastStruck?.GetInstanceId());
    }

    static AllyView View(PartyMember body) =>
        new(body.State.Id, ToCore(body.GlobalPosition), (float)body.State.Hp / body.State.MaxHp, body.IsDown);

    /// <summary>A follower caught on a corner far from its spot is put straight onto it.</summary>
    void Unstick(PartyMember body, Vector2 spot, double delta)
    {
        var id = body.State.Id;
        var far = body.GlobalPosition.DistanceTo(spot) > StuckDistance;
        stuckFor[id] = far && !body.IsMoving ? stuckFor.GetValueOrDefault(id) + delta : 0;
        if (stuckFor[id] < StuckTime) return;
        body.Place(spot, body.Facing);
        stuckFor[id] = 0;
    }

    PartyMember Body(PartyMemberState member)
    {
        if (bodies.TryGetValue(member.Id, out var body)) return body;
        body = MemberScene.Instantiate<PartyMember>();
        body.Name = member.Id;
        body.State = member;
        body.Allies = () => OnField;
        body.Struck += _ => Gauge.Value += LegendGauge.PerHitDealt;
        body.Hurt += _ => Gauge.Value += LegendGauge.PerHitTaken;
        body.Fell += OnFell;
        body.Rose += _ => Changed?.Invoke();
        bodies[member.Id] = body;
        return body;
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);
    static Vector2 ToGodot(NVector2 v) => new(v.X, v.Y);
}
