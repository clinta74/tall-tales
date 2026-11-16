using Godot;
using TallTales.Core.Options;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>
/// The leader's techs in the bottom right corner, always on show in the field: each one's energy
/// cost and, while it cools down, a bar running back up and the seconds left. The one picked with
/// the mouse (see <see cref="Settings.Mouse"/>) is marked. Hidden while anything else has the screen.
/// </summary>
public partial class TechBar : CanvasLayer
{
    const float Width = 132;
    const float Row = 11;

    PartyController? party;
    Bar bar = null!;

    public void Watch(PartyController controller) => party = controller;

    public override void _Ready()
    {
        Layer = 10;
        bar = new Bar { Owner_ = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(bar);
    }

    public override void _Process(double delta)
    {
        bar.Visible = party?.Roster is not null && !Controls.IsLocked && !GetTree().Paused && party.Leader.IsInsideTree();
        if (bar.Visible) bar.QueueRedraw();
    }

    partial class Bar : Control
    {
        public TechBar Owner_ = null!;

        public override void _Draw()
        {
            var party = Owner_.party!;
            var leader = party.Leader;
            var choices = party.TechChoices(leader);
            if (choices.Count == 0) return;
            var picked = party.PickedTech(leader)?.Tech.Id;
            var font = GetThemeDefaultFont();
            var screen = GetViewportRect().Size;
            var height = choices.Count * Row + 16;
            var origin = new Vector2(screen.X - Width - 6, screen.Y - height - 6);
            DrawStyleBox(Ui.SmallWindow(highlighted: false), new Rect2(origin, new Vector2(Width, height)));
            var y = origin.Y + 4;
            foreach (var choice in choices)
            {
                var tech = choice.Tech;
                var left = leader.State.CooldownLeft(tech.Id);
                var ready = choice.Readiness == TechReadiness.Ready;
                var on = tech.Id == picked;
                // The cooldown: a bar filling back up behind the name.
                if (left > 0 && tech.Cooldown > 0)
                {
                    var filled = 1 - left / tech.Cooldown;
                    DrawRect(new Rect2(origin.X + 4, y + 1, (Width - 8) * filled, Row - 2), new Color(0.35f, 0.45f, 0.75f, 0.45f));
                }
                var colour = on ? Ui.Accent : ready ? Ui.Text : new Color(Ui.Text, 0.5f);
                var name = (on ? "▶ " : "  ") + tech.Name + (tech.IsCombo ? " +" : "");
                DrawString(font, new Vector2(origin.X + 4, y + 8), name, HorizontalAlignment.Left, Width - 40, 9, colour);
                var right = left > 0 ? $"{left:0.0}s" : $"{tech.Cost} EN";
                DrawString(font, new Vector2(origin.X + Width - 36, y + 8), right, HorizontalAlignment.Right, 32, 9, colour);
                y += Row;
            }
            DrawString(font, new Vector2(origin.X + 4, y + 8), Hint(), HorizontalAlignment.Left, Width - 8, 9, new Color(Ui.Text, 0.5f));
        }
    }

    /// <summary>Which buttons pick and use a tech, as the options have them.</summary>
    static string Hint()
    {
        static string Short(MouseButtonChoice b) => b switch
        {
            MouseButtonChoice.Wheel => "Wheel", MouseButtonChoice.Left => "L-click", MouseButtonChoice.Right => "R-click",
            MouseButtonChoice.Middle => "M-click", MouseButtonChoice.Back => "Back", MouseButtonChoice.Forward => "Fwd", _ => "",
        };
        var pick = Short(Settings.Mouse[MouseUse.PickTech]);
        var use = Short(Settings.Mouse[MouseUse.Tech]);
        return string.Join("  ", new[] { pick == "" ? "" : $"{pick}: pick", use == "" ? "" : $"{use}: use" }.Where(t => t != ""));
    }
}
