using Godot;
using TallTales.Core.Movement;
using TallTales.Core.Party;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>
/// Puts the <see cref="PartyRoster"/> on the field: one body per member, the leader's trail, and
/// a spot on it for each follower. Switch next/previous hands control to another active member
/// and the camera glides over to them.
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

    /// <summary>Raised when someone joins or the leader changes.</summary>
    public event Action? Changed;

    readonly Dictionary<string, PartyMember> bodies = new();
    readonly Dictionary<string, double> stuckFor = new();
    readonly Trail trail = new(step: 2, maxLength: 160);
    PartyCamera camera = null!;
    float gap = WalkingGap;
    double standingFor;

    public PartyMember Leader => bodies[Roster.Leader.Id];

    /// <summary>The bodies of the members on the field, in party order.</summary>
    public IEnumerable<PartyMember> OnField => Roster.Active.Select(m => bodies[m.Id]);

    public void Start(CharacterDef lead, PartyCamera partyCamera)
    {
        camera = partyCamera;
        Roster = new PartyRoster(lead);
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

    public bool Switch(int step)
    {
        var from = Leader;
        if (!Roster.SwitchLeader(step)) return false;
        from.IsControlled = false;
        Leader.IsControlled = true;
        camera.Target = Leader;
        ReformTrail();
        Changed?.Invoke();
        return true;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (Roster is null || Controls.IsLocked) return;
        var step = e.IsActionPressed("switch_next") ? 1 : e.IsActionPressed("switch_prev") ? -1 : 0;
        if (step != 0 && Switch(step)) GetViewport().SetInputAsHandled();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Roster is null || !Leader.IsInsideTree()) return;

        trail.Record(ToCore(Leader.GlobalPosition));
        standingFor = Leader.IsMoving ? 0 : standingFor + delta;
        var targetGap = standingFor > SettleDelay ? StandingGap : WalkingGap;
        gap = Mathf.MoveToward(gap, targetGap, 40 * (float)delta);

        var followers = Roster.Followers;
        for (var i = 0; i < followers.Count; i++)
        {
            var body = bodies[followers[i].Id];
            var spot = ToGodot(trail.PointBehind(gap * (i + 1)));
            body.FollowPoint = spot;
            Unstick(body, spot, delta);
        }
    }

    /// <summary>
    /// Lays a fresh trail through where everyone is standing, in the order they now follow, so
    /// nobody has to cross the party to get to their spot after a switch or a join.
    /// </summary>
    void ReformTrail()
    {
        var path = Roster.Followers.Reverse().Select(m => bodies[m.Id]).Where(b => b.IsInsideTree())
            .Select(b => ToCore(b.GlobalPosition)).Append(ToCore(Leader.GlobalPosition));
        trail.Reset(path);
        standingFor = 0;
        gap = WalkingGap;
    }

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
        bodies[member.Id] = body;
        return body;
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);
    static Vector2 ToGodot(NVector2 v) => new(v.X, v.Y);
}
