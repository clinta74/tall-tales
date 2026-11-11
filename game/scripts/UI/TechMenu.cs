using Godot;

namespace TallTales.Game;

/// <summary>
/// The quick tech menu. The tech button opens it and the game waits; up and down pick, and the tech
/// (or attack) button again uses the pick. It opens on whatever was used last, so repeating a tech
/// is two presses. Techs that can't be used say why.
/// </summary>
public partial class TechMenu : CanvasLayer
{
    PanelContainer panel = null!;
    VBoxContainer rows = null!;
    Label energy = null!;
    Label says = null!;
    PartyController? party;
    PartyMember? user;
    IReadOnlyList<PartyController.TechChoice> choices = [];
    int index;
    readonly Dictionary<string, string> lastUsed = new();

    public bool IsOpen => panel.Visible;

    public override void _Ready()
    {
        Layer = 25;
        ProcessMode = ProcessModeEnum.Always;

        panel = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(230, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Begin;
        panel.OffsetBottom = -10;
        AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        panel.AddChild(column);

        energy = Ui.Label("", 10, Ui.Accent);
        column.AddChild(energy);
        rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 0);
        column.AddChild(rows);
        says = Ui.Label("", 9, new Color(Ui.Text, 0.85f));
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(210, 0);
        column.AddChild(says);
    }

    public void Watch(PartyController controller) => party = controller;

    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen || party is null || !e.IsActionPressed("tech") || Controls.IsLocked || GetTree().Paused) return;
        var leader = party.Leader;
        if (!leader.IsInsideTree() || leader.IsDown) return;
        GetViewport().SetInputAsHandled();
        Open(leader);
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true)) Move(-1);
        else if (e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true)) Move(1);
        else if (e.IsActionPressed("tech") || e.IsActionPressed("attack") || e.IsActionPressed("ui_accept") || e.IsActionPressed("interact")) Use();
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("dodge") || e.IsActionPressed("menu")) Close();
        else return;
        GetViewport().SetInputAsHandled();
    }

    void Open(PartyMember member)
    {
        user = member;
        choices = party!.TechChoices(member);
        if (choices.Count == 0) return;
        index = lastUsed.TryGetValue(member.State.Id, out var last) ? Math.Max(0, choices.ToList().FindIndex(c => c.Tech.Id == last)) : 0;
        GetTree().Paused = true;
        panel.Visible = true;
        Draw();
    }

    void Close()
    {
        panel.Visible = false;
        GetTree().Paused = false;
    }

    void Move(int by)
    {
        index = (index + by + choices.Count) % choices.Count;
        Draw();
    }

    void Use()
    {
        var choice = choices[index];
        if (choice.Reason is not null) return;
        lastUsed[user!.State.Id] = choice.Tech.Id;
        Close();
        party!.QueueTech(user, choice.Tech);
    }

    void Draw()
    {
        var state = user!.State;
        energy.Text = $"{state.Def.Name}   Energy {state.Energy}/{state.Def.MaxEnergy}";
        foreach (var child in rows.GetChildren()) child.QueueFree();
        for (var i = 0; i < choices.Count; i++)
        {
            var c = choices[i];
            var selected = i == index;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            var colour = c.Reason is not null ? new Color(Ui.Text, 0.45f) : selected ? Ui.Accent : Ui.Text;
            var name = Ui.Label($"{(selected ? "▶" : "  ")} {c.Tech.Name}{(c.Tech.IsCombo ? "  (combo)" : "")}", 11, colour);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(Ui.Label(c.Reason ?? $"{c.Tech.Cost} EN", 10, colour));
            rows.AddChild(row);
        }
        says.Text = choices[index].Tech.Text;
    }
}
