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

    protected override void OnInteract(PartyMember who)
    {
        var toward = who.GlobalPosition - GlobalPosition;
        sprite.Pose(FacingRules.FromMovement(toward.X, toward.Y, sprite.Facing), walking: false);
    }
}
