using Godot;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// One small panel per member on the field, down the top-left corner: face, name, HP and energy.
/// The member being steered has a gold frame; the others are dimmed.
/// </summary>
public partial class PartyHud : CanvasLayer
{
    const int PanelWidth = 104;

    static readonly Color HpFill = new("6cc860");
    static readonly Color EnergyFill = new("58a8e8");

    VBoxContainer column = null!;
    PartyController? party;
    readonly List<(PartyMemberState Member, StatBar Hp, StatBar Energy)> rows = new();

    public override void _Ready()
    {
        Layer = 10;
        column = new VBoxContainer { Position = new Vector2(6, 6) };
        column.AddThemeConstantOverride("separation", 3);
        AddChild(column);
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
            hp.Fraction = (float)member.Hp / member.Def.MaxHp;
            energy.Fraction = (float)member.Energy / member.Def.MaxEnergy;
        }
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
        var panel = new PanelContainer { Modulate = steering ? Colors.White : new Color(1, 1, 1, 0.75f), CustomMinimumSize = new Vector2(PanelWidth, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.SmallWindow(steering));

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 4);
        panel.AddChild(row);

        var sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(member.Def.Look));
        row.AddChild(new TextureRect
        {
            // Head and shoulders from the first (standing, facing down) frame.
            Texture = new AtlasTexture { Atlas = sheet, Region = new Rect2(0, 1, 16, 16) },
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(16, 16),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        });

        var stats = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        stats.AddThemeConstantOverride("separation", 1);
        row.AddChild(stats);
        stats.AddChild(Ui.Label(member.Def.Name, 9, steering ? Ui.Accent : Ui.Text));
        var hp = new StatBar { Fill = HpFill, CustomMinimumSize = new Vector2(0, 3) };
        var energy = new StatBar { Fill = EnergyFill, CustomMinimumSize = new Vector2(0, 2) };
        stats.AddChild(hp);
        stats.AddChild(energy);
        rows.Add((member, hp, energy));
        return panel;
    }
}
