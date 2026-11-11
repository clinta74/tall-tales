using Godot;

namespace TallTales.Game;

/// <summary>A number that pops up over someone who was hit (or healed), drifts up and fades.</summary>
public partial class DamageNumber : Node2D
{
    public static readonly Color Dealt = new("fff4d8");
    public static readonly Color Taken = new("ff7a6a");
    public static readonly Color Healed = new("8cf08a");

    public static void Spawn(Node parent, Vector2 at, string text, Color color)
    {
        var number = new DamageNumber { ZIndex = 20 };
        var label = Ui.Label(text, 9, color);
        label.AddThemeConstantOverride("outline_size", 3);
        label.AddThemeColorOverride("font_outline_color", new Color("20160e"));
        label.HorizontalAlignment = HorizontalAlignment.Center;
        label.Size = new Vector2(40, 12);
        label.Position = new Vector2(-20, -12);
        number.AddChild(label);
        parent.AddChild(number);
        number.GlobalPosition = at + new Vector2((float)GD.RandRange(-3, 3), 0);

        var tween = number.CreateTween();
        tween.TweenProperty(number, "position:y", number.Position.Y - 14, 0.6).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        tween.Parallel().TweenProperty(number, "modulate:a", 0f, 0.25).SetDelay(0.45);
        tween.TweenCallback(Callable.From(number.QueueFree));
    }
}
