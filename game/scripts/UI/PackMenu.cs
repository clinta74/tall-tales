using Godot;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// The pack, on its own button while walking about (fights have their own commands): items to
/// use on anyone in the party, the legends to call on once the gauge is full, and the party,
/// tactics, quests and notebook screens. The game waits while it's open. Up and down pick,
/// interact chooses, back goes back.
/// </summary>
public partial class PackMenu : CanvasLayer
{
    sealed record Entry(string Name, string Right, bool Ready, string Text, Action Pick);

    enum Page { Root, Items, Legends }

    Control shade = null!;
    Label title = null!;
    VBoxContainer rows = null!;
    Label says = null!;
    Label hint = null!;
    PartyController party = null!;
    List<Entry> entries = [];
    int index;
    Page page;

    /// <summary>An item picked, waiting for who to use it on.</summary>
    ItemDef? using_;
    List<PartyMemberState> who = [];

    /// <summary>The legends the party has earned. Set by the game.</summary>
    public Func<IEnumerable<LegendDef>> Legends { get; set; } = () => [];

    /// <summary>Calls on a legend. Set by the game.</summary>
    public Action<LegendDef> Summon { get; set; } = _ => { };

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(260, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 3);
        panel.AddChild(column);
        title = Ui.Label("Pack", 12, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 1);
        column.AddChild(rows);
        says = Ui.Label("", 9, new Color(Ui.Text, 0.85f));
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(240, 0);
        column.AddChild(says);
        hint = Ui.Label("", 8, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Watch(PartyController controller) => party = controller;

    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen || party is null || !e.IsActionPressed("pack") || Controls.IsLocked || GetTree().Paused) return;
        if (!party.Leader.IsInsideTree()) return;
        GetViewport().SetInputAsHandled();
        Open();
    }

    void Open()
    {
        shade.Visible = true;
        GetTree().Paused = true;
        Sound.Play("blip");
        Show(Page.Root);
    }

    void Close()
    {
        shade.Visible = false;
        GetTree().Paused = false;
    }

    /// <summary>Hides the pack while another screen is up, and comes back to it after.</summary>
    void Over(Action<Action> open)
    {
        shade.Visible = false;
        open(() =>
        {
            shade.Visible = true;
            GetTree().Paused = true;
            Show(page);
        });
    }

    void Show(Page to)
    {
        page = to;
        using_ = null;
        title.Text = to switch { Page.Items => "Items", Page.Legends => "Legends", _ => "Pack" };
        entries = to switch
        {
            Page.Items => ItemEntries(),
            Page.Legends => LegendEntries(),
            _ => RootEntries(),
        };
        if (to != Page.Root) entries.Add(new Entry("Back", "", true, "", () => Show(Page.Root)));
        index = Math.Clamp(index, 0, entries.Count - 1);
        if (!entries[index].Ready) index = Math.Max(0, entries.FindIndex(x => x.Ready));
        hint.Text = to == Page.Root ? "Up/Down: pick   Enter: choose   Esc/I: close" : "Up/Down: pick   Enter: choose   Esc: back";
        Draw();
    }

    List<Entry> RootEntries()
    {
        var list = new List<Entry>
        {
            new("Items", $"{Consumables().Sum(c => c.Have)}", true, "Tonics and the like, on anyone in the party.", () => { index = 0; Show(Page.Items); }),
        };
        if (Legends().Any())
            list.Add(new Entry("Legends", party.Gauge.IsFull ? "gauge full" : $"gauge {party.Gauge.Value}%", true,
                "The legends who'll come when you call, once the legend gauge is full.", () => { index = 0; Show(Page.Legends); }));
        list.Add(new Entry("Party", "", true, "Who's in the party, their gear, and who's on the field.", () => Over(back => GetNode<PartyScreen>("../PartyScreen").Open(back))));
        list.Add(new Entry("Tactics", "T", true, "How the others fight when you aren't steering them.", () => Over(back => GetNode<TacticsScreen>("../TacticsScreen").Open(back))));
        list.Add(new Entry("Quests", "", true, "What you're doing, and what's done.", () => Over(back => GetNode<QuestScreen>("../QuestScreen").Open(back))));
        if (GameData.Flags.Has(Core.Story.Notebook.HasFlag))
            list.Add(new Entry("Notebook", "N", true, "Gran's notebook of tall tales.", () => Over(back => GetNode<NotebookScreen>("../NotebookScreen").Open(back))));
        return list;
    }

    IEnumerable<(ItemDef Item, int Have)> Consumables() =>
        party.Pack.Items.Where(i => GameData.Items.Contains(i.Id) && !GameData.Items[i.Id].IsGear)
            .Select(i =>
            {
                var (id, have) = i;
                return (GameData.Items[id], have);
            });

    List<Entry> ItemEntries()
    {
        var list = Consumables().Select(c =>
        {
            var takers = party.Roster.Roster.Where(m => ItemRules.Check(c.Item, m) is null).ToList();
            return new Entry($"{c.Item.Name} ×{c.Have}", takers.Count > 0 ? "" : "nobody needs it", takers.Count > 0, c.Item.Text, () => PickWho(c.Item, takers));
        }).ToList();
        if (list.Count == 0) list.Add(new Entry("(nothing to use)", "", false, "", () => { }));
        return list;
    }

    List<Entry> LegendEntries() =>
        Legends().Select(l => new Entry($"★ {l.Name}", party.Gauge.IsFull ? "call" : "gauge not full", party.Gauge.IsFull,
            $"{l.Feat}: {Ui.Fill(l.FeatText)}", () =>
            {
                Close();
                Summon(l);
            })).ToList();

    /// <summary>Who to use an item on: the list turns into the party for a moment.</summary>
    void PickWho(ItemDef item, List<PartyMemberState> takers)
    {
        using_ = item;
        who = takers;
        title.Text = $"{item.Name} on who?";
        entries = takers.Select(m => new Entry(m.Def.Name, m.IsKnockedOut ? "down" : $"HP {m.Hp}/{m.MaxHp}  EN {m.Energy}", true, "",
            () => UseOn(item, m))).ToList();
        entries.Add(new Entry("Back", "", true, "", () => Show(Page.Items)));
        index = 0;
        Draw();
    }

    void UseOn(ItemDef item, PartyMemberState member)
    {
        var result = party.UseItem(item, member);
        Sound.Play(result.Used ? "heal" : "cancel");
        Show(Page.Items);
        if (!result.Used) says.Text = result.Why ?? "";
    }

    void Draw()
    {
        foreach (var child in rows.GetChildren()) child.QueueFree();
        for (var i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var on = i == index;
            var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Stop };
            row.AddThemeConstantOverride("separation", 6);
            var colour = !e.Ready ? new Color(Ui.Text, 0.45f) : on ? Ui.Accent : Ui.Text;
            var name = Ui.Label($"{(on ? "▶" : "  ")} {e.Name}", 10, colour);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(name);
            row.AddChild(Ui.Label(e.Right, 9, colour));
            var at = i;
            row.MouseEntered += () =>
            {
                if (index == at) return;
                index = at;
                Draw();
            };
            row.GuiInput += input =>
            {
                if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
                index = at;
                Pick();
            };
            rows.AddChild(row);
        }
        says.Text = entries.Count > 0 ? entries[index].Text : "";
    }

    void Pick()
    {
        var entry = entries[index];
        if (!entry.Ready)
        {
            Sound.Play("cancel");
            return;
        }
        Sound.Play("confirm");
        entry.Pick();
    }

    void Back()
    {
        Sound.Play("cancel");
        if (using_ is not null) Show(Page.Items);
        else if (page != Page.Root) Show(Page.Root);
        else Close();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true))
        {
            index = (index + entries.Count - 1) % entries.Count;
            Sound.Play("move");
            Draw();
        }
        else if (e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true))
        {
            index = (index + 1) % entries.Count;
            Sound.Play("move");
            Draw();
        }
        else if (e.IsActionPressed("ui_accept") || e.IsActionPressed("interact")) Pick();
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu")) Back();
        else if (e.IsActionPressed("pack")) Close();
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }) Back();
        else return;
        GetViewport().SetInputAsHandled();
    }
}
