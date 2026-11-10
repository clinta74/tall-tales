using Godot;

namespace TallTales.Game;

/// <summary>Shows the area's name at the top of the screen for a moment on arriving.</summary>
public partial class AreaBanner : CanvasLayer
{
    PanelContainer panel = null!;
    Label label = null!;
    Tween? tween;

    public override void _Ready()
    {
        Layer = 10;
        panel = new PanelContainer { Modulate = Colors.Transparent };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.OffsetTop = 12;
        AddChild(panel);
        label = Ui.Label(size: 12, color: Ui.Accent);
        panel.AddChild(label);
    }

    public void Announce(string name)
    {
        label.Text = name;
        tween?.Kill();
        tween = CreateTween();
        tween.TweenProperty(panel, "modulate:a", 1f, 0.3);
        tween.TweenInterval(1.6);
        tween.TweenProperty(panel, "modulate:a", 0f, 0.5);
    }
}
