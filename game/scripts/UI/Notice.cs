using Godot;

namespace TallTales.Game;

/// <summary>Short messages across the top of the screen (new quests, techs learned), one after another.</summary>
public partial class Notice : CanvasLayer
{
    readonly Queue<(string Text, Color Color)> waiting = new();
    PanelContainer panel = null!;
    Label label = null!;
    bool showing;

    public override void _Ready()
    {
        Layer = 18;
        ProcessMode = ProcessModeEnum.Always;
        panel = new PanelContainer { Modulate = Colors.Transparent };
        panel.AddThemeStyleboxOverride("panel", Ui.SmallWindow(highlighted: true));
        panel.SetAnchorsPreset(Control.LayoutPreset.CenterTop);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.OffsetTop = 44;
        AddChild(panel);
        label = Ui.Label(size: 11);
        label.HorizontalAlignment = HorizontalAlignment.Center;
        panel.AddChild(label);
    }

    public void Post(string text, Color? color = null)
    {
        waiting.Enqueue((Ui.Fill(text), color ?? Ui.Text));
        if (!showing) Next();
    }

    /// <summary>Drops anything still waiting, e.g. on loading a game.</summary>
    public void Clear() => waiting.Clear();

    void Next()
    {
        if (!waiting.TryDequeue(out var next))
        {
            showing = false;
            return;
        }
        showing = true;
        label.Text = next.Text;
        label.AddThemeColorOverride("font_color", next.Color);
        if (next.Color == Ui.Accent) Sound.Play("notice", -4);
        // Shrink to fit the new text before showing it.
        panel.ResetSize();
        // ...and centre it again, or a long message runs off the right of the screen.
        var width = panel.GetCombinedMinimumSize().X;
        panel.OffsetLeft = -width / 2;
        panel.OffsetRight = width / 2;
        var tween = CreateTween();
        tween.TweenProperty(panel, "modulate:a", 1f, 0.2);
        // Linger on a lone message; move along when others are waiting.
        tween.TweenInterval(waiting.Count > 0 ? 1.3 : 2.2);
        tween.TweenProperty(panel, "modulate:a", 0f, 0.35);
        tween.TweenCallback(Callable.From(Next));
    }
}
