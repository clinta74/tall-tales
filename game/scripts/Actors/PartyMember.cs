using Godot;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>
/// A party character on the field. The one the player is steering reads movement and interact
/// input; the rest stand still for now (following and AI arrive in later phases).
/// </summary>
public partial class PartyMember : CharacterBody2D
{
    /// <summary>How far ahead of the feet the interact probe reaches, in pixels.</summary>
    const float Reach = 12;

    [Export] public float Speed { get; set; } = 88;
    [Export] public float Acceleration { get; set; } = 900;
    [Export] public float Deceleration { get; set; } = 1400;

    /// <summary>Whether the player is steering this character.</summary>
    public bool IsControlled { get; set; }

    public Facing Facing => sprite.Facing;

    CharacterSprite sprite = null!;

    public override void _Ready()
    {
        sprite = GetNode<CharacterSprite>("Sprite");
    }

    public override void _PhysicsProcess(double delta)
    {
        var input = IsControlled && !Controls.IsLocked
            ? Input.GetVector("move_left", "move_right", "move_up", "move_down")
            : Vector2.Zero;
        var rate = input == Vector2.Zero ? Deceleration : Acceleration;
        Velocity = Velocity.MoveToward(input * Speed, rate * (float)delta);
        MoveAndSlide();

        var facing = FacingRules.FromMovement(input.X, input.Y, sprite.Facing);
        sprite.Pose(facing, walking: input != Vector2.Zero && GetRealVelocity().LengthSquared() > 4);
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
