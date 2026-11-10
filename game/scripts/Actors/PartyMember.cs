using Godot;
using TallTales.Core.Movement;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// A party character on the field. The one the player is steering reads movement and interact
/// input; the others walk to the spot <see cref="PartyController"/> gives them on the leader's
/// trail (combat AI takes over from following in later phases).
/// </summary>
public partial class PartyMember : CharacterBody2D
{
    /// <summary>How far ahead of the feet the interact probe reaches, in pixels.</summary>
    const float Reach = 12;

    /// <summary>A follower this close to its spot stops rather than shuffling on the spot.</summary>
    const float Arrived = 1.5f;

    /// <summary>How hard a follower closes the gap to its spot: speed per pixel of distance.</summary>
    const float CatchUp = 14;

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

    public Facing Facing => sprite.Facing;

    /// <summary>Whether the character is actually covering ground, not just pushing against a wall.</summary>
    public bool IsMoving => GetRealVelocity().LengthSquared() > 4;

    CharacterSprite sprite = null!;
    LeaderMarker? marker;

    public override void _Ready()
    {
        sprite = GetNode<CharacterSprite>("Sprite");
        if (State is not null) sprite.Sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(State.Def.Look));
        marker = new LeaderMarker { Position = new Vector2(0, -27) };
        AddChild(marker);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (IsControlled) Steer((float)delta);
        else Follow((float)delta);
    }

    void Steer(float delta)
    {
        var input = !Controls.IsLocked
            ? Input.GetVector("move_left", "move_right", "move_up", "move_down")
            : Vector2.Zero;
        var rate = input == Vector2.Zero ? Deceleration : Acceleration;
        Velocity = Velocity.MoveToward(input * Speed, rate * delta);
        MoveAndSlide();

        var facing = FacingRules.FromMovement(input.X, input.Y, sprite.Facing);
        sprite.Pose(facing, walking: input != Vector2.Zero && IsMoving);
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
        MoveAndSlide();

        var moving = Velocity.LengthSquared() > 100;
        var facing = moving ? FacingRules.FromMovement(Velocity.X, Velocity.Y, sprite.Facing) : sprite.Facing;
        sprite.Pose(facing, walking: moving && IsMoving);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsControlled || Controls.IsLocked || !e.IsActionPressed("interact")) return;
        if (TryInteract()) GetViewport().SetInputAsHandled();
    }

    /// <summary>Puts the character down at a spot, standing still and facing a direction.</summary>
    public void Place(Vector2 position, Facing facing)
    {
        Position = position;
        FollowPoint = position;
        Velocity = Vector2.Zero;
        ResetPhysicsInterpolation();
        sprite.Pose(facing, walking: false);
    }

    bool TryInteract()
    {
        var (x, y) = Facing.Step();
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = 5 },
            Transform = new Transform2D(0, GlobalPosition + new Vector2(x, y) * Reach + new Vector2(0, -3)),
            CollisionMask = PhysicsLayers.Props,
            CollideWithBodies = true,
        };
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(query, 4))
        {
            if (hit["collider"].As<GodotObject>() is FieldEntity entity)
            {
                entity.Interact(this);
                return true;
            }
        }
        return false;
    }
}
