using Godot;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>A townsperson who stands in place and turns to face whoever talks to them.</summary>
public partial class Npc : FieldEntity
{
    CharacterSprite sprite = null!;

    public Facing Facing => sprite.Facing;

    public override void _Ready()
    {
        sprite = GetNode<CharacterSprite>("Sprite");
        if (Data.Look is { } look) sprite.Sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(look));
    }

    /// <summary>Walks (or stands, for zero) the way it's moving: for an animal being driven, or someone in a scene.</summary>
    public void Stride(Vector2 velocity)
    {
        if (velocity.LengthSquared() < 1) sprite.Pose(sprite.Facing, walking: false);
        else sprite.Pose(FacingRules.FromMovement(velocity.X, velocity.Y, sprite.Facing), walking: true);
    }

    /// <summary>Turns to face a direction.</summary>
    public void Face(Vector2 direction)
    {
        if (direction != Vector2.Zero) sprite.Pose(FacingRules.Toward(direction.X, direction.Y), walking: false);
    }

    /// <summary>A swing (an axe, a hammer), for a scene.</summary>
    public void Swing(double seconds) => sprite.Perform(Act.Attack, seconds);

    protected override void OnInteract(PartyMember who)
    {
        var toward = who.GlobalPosition - GlobalPosition;
        sprite.Pose(FacingRules.FromMovement(toward.X, toward.Y, sprite.Facing), walking: false);
    }
}
