using Godot;

namespace TallTales.Game;

/// <summary>A full-screen black fade for map changes. Starts black, so the first map fades in.</summary>
public partial class ScreenFade : CanvasLayer
{
    const double Seconds = 0.25;

    ColorRect black = null!;

    public override void _Ready()
    {
        Layer = 50;
        black = new ColorRect { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore };
        black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(black);
    }

    public SignalAwaiter Out() => FadeTo(1);

    public SignalAwaiter In() => FadeTo(0);

    SignalAwaiter FadeTo(float alpha)
    {
        var tween = CreateTween();
        tween.TweenProperty(black, "color:a", alpha, Seconds);
        return ToSignal(tween, Tween.SignalName.Finished);
    }
}
