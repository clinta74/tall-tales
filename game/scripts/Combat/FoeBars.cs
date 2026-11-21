using Godot;

namespace TallTales.Game;

/// <summary>
/// In a battle, an enemy's own status under its feet: its health (red), its turn gauge (blue,
/// filling towards its turn, bright when it's ready), and its poise (amber, emptying as it's hit;
/// a flashing red bar while it's broken), with a word for anything else wrong with it (BROKEN,
/// BLIND). Hidden outside battles.
/// </summary>
public partial class FoeBars : Node2D
{
    public Enemy Owner_ { get; init; } = null!;

    Label tag = null!;

    public override void _Ready()
    {
        ZIndex = 20;
        // Kept the same size under a big critter as a small one, only widened.
        TopLevel = true;
        tag = Ui.Label("", 8, new Color("ff8070"));
        tag.AddThemeConstantOverride("outline_size", 3);
        tag.AddThemeColorOverride("font_outline_color", new Color("20160e"));
        tag.HorizontalAlignment = HorizontalAlignment.Center;
        tag.Size = new Vector2(60, 10);
        tag.Position = new Vector2(-30, 10);
        AddChild(tag);
    }

    public override void _Process(double delta)
    {
        var shown = Owner_.InBattle && !Owner_.IsDown;
        Visible = shown;
        if (!shown) return;
        GlobalPosition = Owner_.GlobalPosition + new Vector2(0, 4);
        tag.Text = Owner_.IsBroken ? "BROKEN" : Owner_.IsBlind ? "BLIND" : "";
        tag.Modulate = Owner_.IsBroken && Time.GetTicksMsec() / 180 % 2 == 0 ? new Color(1, 1, 1, 0.55f) : Colors.White;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var width = 16 + 6 * Owner_.Def.Scale;
        var left = -width / 2;
        DrawRect(new Rect2(left - 1, -1, width + 2, 10), new Color(0, 0, 0, 0.6f));
        Bar(0, Owner_.HpShare, new Color("e04a3a"));
        var ready = Owner_.BattleGauge >= 1;
        Bar(3, Owner_.BattleGauge, ready ? new Color("e8f4ff") : new Color("6aa8e8"));
        if (Owner_.IsBroken)
        {
            var flash = Time.GetTicksMsec() / 180 % 2 == 0;
            Bar(6, 1, flash ? new Color("e05040") : new Color("7a2a22"));
        }
        else Bar(6, Owner_.PoiseShare, new Color("ffc850"));

        void Bar(float y, float share, Color colour) =>
            DrawRect(new Rect2(left, y, width * Math.Clamp(share, 0, 1), 2), colour);
    }
}
