using Godot;
using TallTales.Core.Items;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>
/// The battle's screens. Bottom left, the party: HP, energy and each one's time gauge. Bottom
/// right, when someone's gauge fills, their commands: Attack, Techs, Items, Legends, Guard and Run. Up
/// and down (or the mouse) pick, interact or attack chooses, back goes back. Then the target: left
/// and right go through them (a ▼ over it), or click one.
/// </summary>
public partial class BattleMenu : CanvasLayer
{
    sealed record Entry(string Name, string Right, bool Ready, string Text, Action Pick);

    enum Page { Root, Techs, Items, Legends }

    PanelContainer status = null!;
    VBoxContainer statusRows = null!;
    PanelContainer panel = null!;
    Label title = null!;
    VBoxContainer rows = null!;
    Label says = null!;
    Label hint = null!;

    BattleDirector? director;
    PartyMember? member;
    Action<BattleCommand>? chosen;
    List<PartyMember> shown = [];
    List<Entry> entries = [];
    int index;
    Page page;

    /// <summary>Picking a target: who can be picked, which is pointed at, and what picking does.</summary>
    List<Node2D>? targets;
    int targetIndex;
    Action<Node2D>? onTarget;
    TargetMark mark = null!;

    public bool IsOpen => panel.Visible;

    public override void _Ready()
    {
        Layer = 24;
        ProcessMode = ProcessModeEnum.Always;

        status = new PanelContainer { Visible = false };
        status.AddThemeStyleboxOverride("panel", Ui.Window());
        status.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        status.GrowVertical = Control.GrowDirection.Begin;
        (status.OffsetLeft, status.OffsetBottom) = (8, -8);
        AddChild(status);
        statusRows = new VBoxContainer();
        statusRows.AddThemeConstantOverride("separation", 2);
        status.AddChild(statusRows);

        panel = new PanelContainer { Visible = false, CustomMinimumSize = new Vector2(220, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        panel.GrowHorizontal = Control.GrowDirection.Begin;
        panel.GrowVertical = Control.GrowDirection.Begin;
        (panel.OffsetRight, panel.OffsetBottom) = (-8, -8);
        AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        panel.AddChild(column);
        title = Ui.Label("", 10, Ui.Accent);
        column.AddChild(title);
        rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 0);
        column.AddChild(rows);
        says = Ui.Label("", 9, new Color(Ui.Text, 0.85f));
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(200, 0);
        column.AddChild(says);
        hint = Ui.Label("", 8, new Color(Ui.Text, 0.6f));
        column.AddChild(hint);

        mark = new TargetMark { Visible = false };
    }

    // ---- The party's gauges ----------------------------------------------------------------------

    public void ShowStatus(BattleDirector battle, List<PartyMember> members)
    {
        director = battle;
        shown = members;
        foreach (var child in statusRows.GetChildren()) child.QueueFree();
        foreach (var m in members)
        {
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 6);
            var name = Ui.Label(m.State.Def.Name, 9);
            name.CustomMinimumSize = new Vector2(52, 0);
            row.AddChild(name);
            var hp = Ui.Label("", 9);
            hp.CustomMinimumSize = new Vector2(64, 0);
            row.AddChild(hp);
            var en = Ui.Label("", 9, new Color("8ccff0"));
            en.CustomMinimumSize = new Vector2(38, 0);
            row.AddChild(en);
            var gauge = new ColorRect { Color = new Color(0, 0, 0, 0.5f), CustomMinimumSize = new Vector2(54, 5), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            gauge.AddChild(new ColorRect { Color = Ui.Accent, Size = new Vector2(0, 5) });
            row.AddChild(gauge);
            statusRows.AddChild(row);
        }
        status.Visible = true;
    }

    public void HideStatus() => status.Visible = false;

    public override void _Process(double delta)
    {
        if (status.Visible && director is not null)
        {
            var i = 0;
            foreach (var child in statusRows.GetChildren())
            {
                if (child is not HBoxContainer row || i >= shown.Count) continue;
                var m = shown[i++];
                if (!IsInstanceValid(m)) continue;
                var turn = m == member && IsOpen;
                var down = m.IsDown;
                ((Label)row.GetChild(0)).AddThemeColorOverride("font_color", down ? new Color(Ui.Text, 0.4f) : turn ? Ui.Accent : Ui.Text);
                ((Label)row.GetChild(1)).Text = down ? "down" : $"HP {m.State.Hp}/{m.State.MaxHp}";
                ((Label)row.GetChild(2)).Text = $"{m.State.Energy} EN";
                var full = director.GaugeOf(m);
                var fill = (ColorRect)row.GetChild(3).GetChild(0);
                fill.Size = new Vector2(54 * full, 5);
                fill.Color = director.InWaitingCombo(m) ? new Color("f0b060") : full >= 1 ? new Color("fff0a0") : Ui.Accent;
            }
        }
        // The mark lives on the map it points at, so it goes when that map does.
        if (!IsInstanceValid(mark)) mark = new TargetMark { Visible = false };
        if (targets is not null && targetIndex < targets.Count && IsInstanceValid(targets[targetIndex]))
        {
            var t = targets[targetIndex];
            if (mark.GetParent() != t.GetParent())
            {
                mark.GetParent()?.RemoveChild(mark);
                t.GetParent()?.AddChild(mark);
            }
            var scale = t is Enemy e ? e.Def.Scale : 1;
            mark.GlobalPosition = t.GlobalPosition + new Vector2(0, -30 * scale);
            mark.Visible = true;
        }
        else mark.Visible = false;
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(mark) && !mark.IsInsideTree()) mark.Free();
    }

    // ---- Commands -------------------------------------------------------------------------------

    public void Open(PartyMember who, BattleDirector battle, Action<BattleCommand> onChosen)
    {
        member = who;
        director = battle;
        chosen = onChosen;
        targets = null;
        panel.Visible = true;
        Sound.Play("blip");
        Show(Page.Root);
    }

    public void Close()
    {
        panel.Visible = false;
        targets = null;
        if (IsInstanceValid(mark)) mark.Visible = false;
        member = null;
    }

    void Choose(BattleCommand command)
    {
        var then = chosen;
        Sound.Play("confirm");
        Close();
        then?.Invoke(command);
    }

    void Show(Page to)
    {
        page = to;
        targets = null;
        var m = member!;
        title.Text = to switch
        {
            Page.Techs => $"{m.State.Def.Name}: Techs",
            Page.Items => $"{m.State.Def.Name}: Items",
            Page.Legends => $"{m.State.Def.Name}: Legends",
            _ => $"{m.State.Def.Name}'s turn",
        };
        entries = to switch
        {
            Page.Techs => TechEntries(m),
            Page.Items => ItemEntries(m),
            Page.Legends => LegendEntries(),
            _ => RootEntries(m),
        };
        if (to != Page.Root) entries.Add(new Entry("Back", "", true, "", () => Show(Page.Root)));
        index = Math.Max(0, entries.FindIndex(e => e.Ready));
        hint.Text = "Up/Down: pick   Enter: choose" + (to == Page.Root ? "" : "   Esc: back");
        Draw();
    }

    List<Entry> RootEntries(PartyMember m)
    {
        var party = director!.Party;
        var list = new List<Entry>
        {
            new("Attack", "", true, "One good swing at one of them.", () => PickEnemy(t => Choose(new BattleCommand.Attack(t)))),
        };
        var techs = party.TechChoices(m);
        if (techs.Count > 0) list.Add(new Entry("Techs", "›", true, "Techs of their own, and combos with someone else in the party.", () => Show(Page.Techs)));
        if (Consumables().Any()) list.Add(new Entry("Items", "›", true, "Something from the pack.", () => Show(Page.Items)));
        if (director.Legends().Any())
            list.Add(new Entry("Legends", party.Gauge.IsFull ? "›" : "gauge not full", party.Gauge.IsFull,
                "Call on a legend's Great Feat once the legend gauge is full.", () => Show(Page.Legends)));
        list.Add(new Entry("Guard", "", true, "Brace until their next turn: hits do half.", () => Choose(new BattleCommand.Guard())));
        var boss = director.AgainstBoss;
        list.Add(new Entry("Run", boss ? "not from this" : "", !boss, boss ? "There's no running from this one." : "Get away. They'll lose track of you for a little while.",
            () => Choose(new BattleCommand.Run())));
        return list;
    }

    List<Entry> TechEntries(PartyMember m) =>
        director!.Party.TechChoices(m).Select(c =>
        {
            // In a battle the pair walk into place, so a partner being far off doesn't matter.
            var ready = c.Readiness is TechReadiness.Ready or TechReadiness.PartnerTooFar;
            var right = ready ? $"{c.Tech.Cost} EN" : c.Reason ?? "";
            var name = c.Tech.IsCombo ? $"{c.Tech.Name} (combo)" : c.Tech.Name;
            Action pick = c.Tech.Effect == TechEffect.Heal
                ? () => Choose(new BattleCommand.Tech(c.Tech, null))
                : () => PickEnemy(t => Choose(new BattleCommand.Tech(c.Tech, t)));
            return new Entry(name, right, ready, $"{Ui.Fill(c.Tech.Text)} {InBattle(c.Tech, m)}".Trim(), pick);
        }).ToList();

    /// <summary>What a tech does in a battle, beyond its usual description.</summary>
    static string InBattle(TechDef tech, PartyMember user)
    {
        if (tech.Effect == TechEffect.Heal)
            return $"Heals about {TechRules.ScaledHeal(tech.Power, user.State.Level)} HP.";
        var notes = new List<string>();
        if (tech.IsCombo) notes.Add("Takes both your turns: it goes once your partner's gauge is full too.");
        if (tech.Area == TechArea.Around) notes.Add("Hits every enemy round you.");
        else if (tech.Area == TechArea.Between) notes.Add("Hits everything between the two of you.");
        else if (tech.Lunge > 0) notes.Add("Bowls on into the enemy beside it.");
        if (tech.Stuns > 0) notes.Add("Ties it up: it loses its turn.");
        if (tech.Pulls) notes.Add("Yanks it: it loses time.");
        if (tech.Breaks > 0) notes.Add("Cracks armour.");
        if (tech.Blinds > 0) notes.Add("Blinds: they miss far more.");
        if (tech.Knockback >= 200) notes.Add("Heavy: breaks poise fast.");
        return string.Join(" ", notes);
    }

    IEnumerable<(ItemDef Item, int Have)> Consumables() =>
        director!.Party.Pack.Items.Where(i => GameData.Items.Contains(i.Id) && !GameData.Items[i.Id].IsGear)
            .Select(i =>
            {
                var (id, have) = i;
                return (GameData.Items[id], have);
            });

    List<Entry> ItemEntries(PartyMember m) =>
        Consumables().Select(c =>
        {
            var allies = director!.Party.OnField.Where(a => ItemRules.Check(c.Item, a.State) is null).ToList();
            var ready = allies.Count > 0;
            return new Entry($"{c.Item.Name} ×{c.Have}", ready ? "" : "nobody needs it", ready, c.Item.Text,
                () => PickAlly(allies, a => Choose(new BattleCommand.Item(c.Item, a))));
        }).ToList();

    List<Entry> LegendEntries() =>
        director!.Legends().Select(l => new Entry($"★ {l.Name}", l.Feat, director.Party.Gauge.IsFull, Ui.Fill(l.FeatText),
            () => Choose(new BattleCommand.Legend(l)))).ToList();

    void Draw()
    {
        foreach (var child in rows.GetChildren()) child.QueueFree();
        rows.Visible = true;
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
                if (index == at || targets is not null) return;
                index = at;
                Draw();
            };
            row.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && targets is null)
                {
                    index = at;
                    Pick();
                }
            };
            rows.AddChild(row);
        }
        says.Text = entries.Count > 0 ? entries[index].Text : "";
    }

    void Move(int by)
    {
        if (entries.Count == 0) return;
        index = (index + by + entries.Count) % entries.Count;
        Sound.Play("move");
        Draw();
    }

    void Pick()
    {
        var entry = entries[index];
        if (!entry.Ready)
        {
            Sound.Play("cancel");
            return;
        }
        entry.Pick();
    }

    // ---- Targets ----------------------------------------------------------------------------------

    void PickEnemy(Action<Enemy> then)
    {
        var foes = director!.Foes.OrderBy(f => f.GlobalPosition.X).ThenBy(f => f.GlobalPosition.Y).Cast<Node2D>().ToList();
        if (foes.Count == 0) return;
        // Starting on the nearest.
        var start = foes.IndexOf(foes.MinBy(f => f.GlobalPosition.DistanceSquaredTo(member!.GlobalPosition))!);
        Target(foes, start, t => then((Enemy)t), "Pick a target");
    }

    void PickAlly(List<PartyMember> allies, Action<PartyMember> then)
    {
        if (allies.Count == 0) return;
        var list = allies.OrderBy(a => a.GlobalPosition.X).Cast<Node2D>().ToList();
        Target(list, Math.Max(0, list.IndexOf(member!)), t => then((PartyMember)t), "Use it on who?");
    }

    void Target(List<Node2D> list, int start, Action<Node2D> then, string what)
    {
        targets = list;
        targetIndex = start;
        onTarget = then;
        rows.Visible = false;
        says.Text = what;
        hint.Text = "Left/Right: target   Enter: go   Esc: back   or click one";
        Sound.Play("move");
    }

    void StepTarget(int by)
    {
        if (targets is null || targets.Count == 0) return;
        targetIndex = (targetIndex + by + targets.Count) % targets.Count;
        Sound.Play("move");
    }

    void ConfirmTarget()
    {
        if (targets is null || targetIndex >= targets.Count || !IsInstanceValid(targets[targetIndex])) return;
        var t = targets[targetIndex];
        targets = null;
        onTarget?.Invoke(t);
    }

    /// <summary>A click in the world picks whichever target is under it.</summary>
    bool ClickTarget(Vector2 screen)
    {
        if (targets is null || member is null) return false;
        var world = member.GetCanvasTransform().AffineInverse() * screen;
        var best = -1;
        var nearest = 16f;
        for (var i = 0; i < targets.Count; i++)
        {
            var t = targets[i];
            if (!IsInstanceValid(t)) continue;
            var body = t.GlobalPosition + new Vector2(0, -8 * (t is Enemy e ? e.Def.Scale : 1));
            var distance = body.DistanceTo(world);
            if (distance > nearest) continue;
            nearest = distance;
            best = i;
        }
        if (best < 0) return false;
        targetIndex = best;
        ConfirmTarget();
        return true;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        static bool Pressed(InputEvent e, params string[] actions) => actions.Any(a => e.IsActionPressed(a, allowEcho: true));

        if (targets is not null)
        {
            if (Pressed(e, "ui_left", "ui_up", "move_left", "move_up")) StepTarget(-1);
            else if (Pressed(e, "ui_right", "ui_down", "move_right", "move_down")) StepTarget(1);
            else if (e.IsActionPressed("ui_accept") || e.IsActionPressed("interact") || e.IsActionPressed("attack")) ConfirmTarget();
            else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("dodge"))
            {
                Sound.Play("cancel");
                Show(page);
            }
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) ClickTarget(click.Position);
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right })
            {
                Sound.Play("cancel");
                Show(page);
            }
            else return;
            GetViewport().SetInputAsHandled();
            return;
        }

        if (Pressed(e, "ui_up", "move_up")) Move(-1);
        else if (Pressed(e, "ui_down", "move_down")) Move(1);
        else if (e.IsActionPressed("ui_accept") || e.IsActionPressed("interact") || e.IsActionPressed("attack")) Pick();
        else if ((e.IsActionPressed("ui_cancel") || e.IsActionPressed("dodge")) && page != Page.Root)
        {
            Sound.Play("cancel");
            Show(Page.Root);
        }
        else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } && page != Page.Root)
        {
            Sound.Play("cancel");
            Show(Page.Root);
        }
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>The ▼ bobbing over whatever's being targeted.</summary>
    partial class TargetMark : Node2D
    {
        public override void _Ready()
        {
            ZIndex = 50;
            ProcessMode = ProcessModeEnum.Always;
        }

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            var bob = Mathf.Sin(Time.GetTicksMsec() / 120f) * 2;
            Vector2[] points = [new(-5, bob - 5), new(5, bob - 5), new(0, bob + 2)];
            DrawColoredPolygon(points, Ui.Accent);
            DrawPolyline([.. points, points[0]], new Color("3a2a10"), 1);
        }
    }
}
