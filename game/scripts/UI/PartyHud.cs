using Godot;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// One small panel per member on the field, down the top-left corner: face, name, HP and energy.
/// The member being steered has a gold frame; the others are dimmed, and anyone knocked out says so.
/// Once the party can call on a legend, the legend gauge sits underneath, glinting when full.
/// </summary>
public partial class PartyHud : CanvasLayer
{
    const int PanelWidth = 104;

    static readonly Color HpFill = new("6cc860");
    static readonly Color HpLow = new("e8a040");
    static readonly Color EnergyFill = new("58a8e8");
    static readonly Color KnockedOut = new("ff7a6a");
    static readonly Color GaugeFill = new("e8c870");
    static readonly Color GaugeFull = new("fff4b0");

    VBoxContainer column = null!;
    PartyController? party;
    readonly List<(PartyMemberState Member, StatBar Hp, StatBar Energy)> rows = new();
    Control gaugePanel = null!;
    StatBar gauge = null!;

    /// <summary>Whether to show the legend gauge: once there's a legend to call. Set by the game.</summary>
    public Func<bool> ShowGauge { get; set; } = () => false;

    public override void _Ready()
    {
        Layer = 10;
        column = new VBoxContainer { Position = new Vector2(6, 6) };
        column.AddThemeConstantOverride("separation", 3);
        AddChild(column);

        var holder = new VBoxContainer { Position = new Vector2(6, 0) };
        AddChild(holder);
        var legend = new PanelContainer { CustomMinimumSize = new Vector2(PanelWidth, 0), Visible = false };
        legend.AddThemeStyleboxOverride("panel", Ui.SmallWindow(highlighted: false));
        var inside = new VBoxContainer();
        inside.AddThemeConstantOverride("separation", 1);
        legend.AddChild(inside);
        inside.AddChild(Ui.Label("Legend", 9, Ui.Accent));
        gauge = new StatBar { Fill = GaugeFill, CustomMinimumSize = new Vector2(0, 3) };
        inside.AddChild(gauge);
        holder.AddChild(legend);
        gaugePanel = legend;
    }

    public void Watch(PartyController controller)
    {
        party = controller;
        party.Changed += Rebuild;
        Rebuild();
    }

    public override void _Process(double delta)
    {
        foreach (var (member, hp, energy) in rows)
        {
            hp.Fraction = (float)member.Hp / member.MaxHp;
            hp.Fill = hp.Fraction <= 0.25f ? HpLow : HpFill;
            energy.Fraction = (float)member.Energy / member.MaxEnergy;
        }

        if (party is null) return;
        gaugePanel.Visible = ShowGauge();
        // Sits just under the member panels.
        gaugePanel.GetParent<Control>().Position = new Vector2(6, column.Position.Y + column.Size.Y + 3);
        gauge.Fraction = party.Gauge.Fraction;
        gauge.Fill = party.Gauge.IsFull && Time.GetTicksMsec() / 250 % 2 == 0 ? GaugeFull : GaugeFill;
    }

    void Rebuild()
    {
        if (party is null) return;
        foreach (var child in column.GetChildren()) child.QueueFree();
        rows.Clear();
        foreach (var member in party.Roster.Active) column.AddChild(Panel(member, member == party.Roster.Leader));
    }

    Control Panel(PartyMemberState member, bool steering)
    {
        var dimmed = !steering || member.IsKnockedOut;
        var panel = new PanelContainer { Modulate = dimmed ? new Color(1, 1, 1, 0.75f) : Colors.White, CustomMinimumSize = new Vector2(PanelWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.SmallWindow(steering));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        panel.AddChild(row);

        var sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(member.Def.Look));
        row.AddChild(new TextureRect
        {
            // Head and shoulders from the first (standing, facing down) frame.
            Texture = new AtlasTexture { Atlas = sheet, Region = Face(sheet) },
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(24, 24),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        });

        var stats = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        stats.AddThemeConstantOverride("separation", 1);
        row.AddChild(stats);
        var name = new HBoxContainer();
        name.AddThemeConstantOverride("separation", 4);
        stats.AddChild(name);
        name.AddChild(Ui.Label(member.Def.Name, 9, steering ? Ui.Accent : Ui.Text));
        name.AddChild(Ui.Label($"Lv{member.Level}", 8, new Color(Ui.Text, 0.7f)));
        if (member.IsKnockedOut) name.AddChild(Ui.Label("KO", 9, KnockedOut));
        var hp = new StatBar { Fill = HpFill, CustomMinimumSize = new Vector2(0, 3) };
        var energy = new StatBar { Fill = EnergyFill, CustomMinimumSize = new Vector2(0, 2) };
        stats.AddChild(hp);
        stats.AddChild(energy);
        rows.Add((member, hp, energy));
        return panel;
    }

    /// <summary>The head of the first frame: a square three quarters of its width, below the headroom left for hats.</summary>
    static Rect2 Face(Texture2D sheet)
    {
        var (w, h) = CharacterSprite.FrameSize(sheet);
        return new Rect2(w / 8, h - w * 3 / 2 - w / 8, w * 3 / 4, w * 3 / 4);
    }
}
