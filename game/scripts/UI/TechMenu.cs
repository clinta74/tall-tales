using Godot;
using TallTales.Core.Items;
using TallTales.Core.Legends;

namespace TallTales.Game;

/// <summary>
/// The quick tech menu. The tech button opens it and the game waits; up and down pick, and the tech
/// (or attack) button again uses the pick. It opens on whatever was used last, so repeating a tech
/// is two presses. Below the techs are the legends the party can call on, ready once the legend
/// gauge is full. Anything that can't be used yet says why.
/// </summary>
public partial class TechMenu : CanvasLayer
{
    /// <summary>One line of the menu.</summary>
    /// <param name="Key">Remembers the last pick between openings.</param>
    /// <param name="Right">The cost, or why it can't be used.</param>
    sealed record Entry(string Key, string Name, string Right, bool Ready, string Text, Action Use);

    PanelContainer panel = null!;
    VBoxContainer rows = null!;
    Label energy = null!;
    Label says = null!;
    PartyController? party;
    PartyMember? user;
    List<Entry> entries = [];
    int index;
    readonly Dictionary<string, string> lastUsed = new();

    /// <summary>The legends the party has earned. Set by the game.</summary>
    public Func<IEnumerable<LegendDef>> Legends { get; set; } = () => [];

    /// <summary>Calls on a legend. Set by the game.</summary>
    public Action<LegendDef> Summon { get; set; } = _ => { };

    public bool IsOpen => panel.Visible;

    public override void _Ready()
    {
        Layer = 25;
        ProcessMode = ProcessModeEnum.Always;

        panel = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(250, 0) };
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
        says.CustomMinimumSize = new Vector2(230, 0);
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
        entries = Entries(member);
        if (entries.Count == 0) return;
        index = lastUsed.TryGetValue(member.State.Id, out var last) ? Math.Max(0, entries.FindIndex(c => c.Key == last)) : 0;
        GetTree().Paused = true;
        panel.Visible = true;
        Draw();
    }

    List<Entry> Entries(PartyMember member)
    {
        var list = party!.TechChoices(member)
            .Select(c => new Entry(c.Tech.Id, $"{c.Tech.Name}{(c.Tech.IsCombo ? "  (combo)" : "")}", c.Reason ?? $"{c.Tech.Cost} EN",
                c.Reason is null, c.Tech.Text, () => party.QueueTech(member, c.Tech)))
            .ToList();
        foreach (var (id, have) in party.Pack.Items.Where(i => GameData.Items.Contains(i.Id) && !GameData.Items[i.Id].IsGear))
        {
            var item = GameData.Items[id];
            // Reviving items go to whoever's down; everything else to whoever's using it.
            var revivesOnly = item.Revive > 0 && item.Heal == 0 && item.Energy == 0;
            var target = revivesOnly ? party.OnField.FirstOrDefault(b => b.IsDown) : member;
            var why = target is null ? "nobody's down" : ItemRules.Check(item, target.State);
            var right = why ?? (target == member ? "item" : $"on {target!.State.Def.Name}");
            list.Add(new Entry($"item:{id}", $"{item.Name} ×{have}", right, why is null, item.Text,
                () => party.UseItem(item, target!.State)));
        }
        var full = party.Gauge.IsFull;
        list.AddRange(Legends().Select(l => new Entry($"legend:{l.Id}", Ui.Fill($"★ {l.Name}: {l.Feat}"), full ? "Legend" : "gauge not full",
            full, l.FeatText, () => Summon(l))));
        return list;
    }

    void Close()
    {
        panel.Visible = false;
        GetTree().Paused = false;
    }

    void Move(int by)
    {
        index = (index + by + entries.Count) % entries.Count;
        Draw();
    }

    void Use()
    {
        var entry = entries[index];
        if (!entry.Ready) return;
        lastUsed[user!.State.Id] = entry.Key;
        Close();
        entry.Use();
    }

    void Draw()
    {
        var state = user!.State;
        energy.Text = $"{state.Def.Name}   Energy {state.Energy}/{state.MaxEnergy}";
        foreach (var child in rows.GetChildren()) child.QueueFree();
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var selected = i == index;
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            var colour = !e.Ready ? new Color(Ui.Text, 0.45f) : selected ? Ui.Accent : Ui.Text;
            var name = Ui.Label($"{(selected ? "▶" : "  ")} {e.Name}", 11, colour);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(Ui.Label(e.Right, 10, colour));
            rows.AddChild(row);
        }
        says.Text = Ui.Fill(entries[index].Text);
    }
}
