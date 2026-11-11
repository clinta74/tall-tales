using Godot;

namespace TallTales.Game;

/// <summary>The part of a fighter that can be hit. <see cref="Hitbox"/>es look for these.</summary>
public partial class Hurtbox : Area2D
{
    public Combatant Target { get; set; } = null!;

    public static Hurtbox Create(Combatant target, uint layer, Rect2 area)
    {
        var box = new Hurtbox
        {
            Name = "Hurtbox",
            Target = target,
            CollisionLayer = layer,
            CollisionMask = 0,
            Monitoring = false,
            Monitorable = true,
        };
        box.AddChild(new CollisionShape2D { Position = area.GetCenter(), Shape = new RectangleShape2D { Size = area.Size } });
        return box;
    }
}
