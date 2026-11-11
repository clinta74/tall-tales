using Godot;
using TallTales.Core.Party;
using TallTales.Core.Tactics;

namespace TallTales.Game;

/// <summary>
/// Sets how each party member fights while the player isn't steering them: aggression, which
/// enemy to go for, helping fallen allies up, when to fall back, when to heal, and whether to save
/// energy for combo techs. Opens from the pause menu or
/// straight from the field with the tactics button, mid-fight included; the game waits while it's up.
/// </summary>
public partial class TacticsScreen : CanvasLayer
{
    static readonly (string Name, string Says)[] AggressionText =
    [
        ("Reckless", "Charges anything in sight, throws full combos, and won't back off however hurt."),
        ("Aggressive", "Goes after enemies well ahead of you and finishes every combo."),
        ("Balanced", "Fights whatever comes near you, two swings at a time, and stays close."),
        ("Defensive", "Sticks by your side, hits only what gets close, and dodges whenever it can."),
        ("Passive", "Never starts a fight; just follows and dodges. Good for slipping past."),
    ];

    static readonly (string Name, string Says)[] TargetText =
    [
        ("Nearest", "Goes for whatever is closest."),
        ("Weakest", "Goes for whatever has the least HP left, to finish it off."),
        ("Strongest", "Goes for whatever has the most HP left."),
        ("Your target", "Goes for whatever you last hit."),
        ("Your attacker", "Goes for whatever is coming after you."),
    ];

    static readonly (string Name, string Says)[] HelpText =
    [
        ("Off", "Leaves fallen allies for you to help up."),
        ("On", "Helps fallen allies to their feet when no enemy is on top of them."),
    ];

    static readonly (string Name, string Says)[] HealText =
    [
        ("Never", "Saves healing techs for when you use them yourself."),
        ("Below 25% HP", "Uses a healing tech on anyone, themselves included, whose HP drops to a quarter."),
        ("Below 50% HP", "Uses a healing tech on anyone, themselves included, whose HP drops to half."),
    ];

    static readonly (string Name, string Says)[] SaveText =
    [
        ("Spend freely", "Spends energy on techs whenever their fighting style says to."),
        ("Save for combos", "Keeps enough energy back for a combo tech, so it's ready when you call for one."),
    ];

    static readonly (string Name, string Says)[] RetreatText =
    [
        ("Never", "Keeps fighting however hurt."),
        ("At 25% HP", "Falls back behind you once HP drops to a quarter (not when Reckless)."),
        ("At 50% HP", "Falls back behind you once HP drops to half (not when Reckless)."),
    ];

    ColorRect shade = null!;
    Label who = null!;
    Label says = null!;
    CycleButton aggression = null!, target = null!, helpUp = null!, retreat = null!, heal = null!, save = null!;
    PartyController? party;
    int member;
    bool pausedHere;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;

        shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(320, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 5);
        panel.AddChild(column);

        var title = Ui.Label("Tactics", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);

        who = Ui.Label("", 11);
        who.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(who);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 3);
        column.AddChild(grid);
        aggression = Row(grid, "Fighting", AggressionText, (t, i) => t.Aggression = (Aggression)i);
        target = Row(grid, "Target", TargetText, (t, i) => t.Target = (TargetPriority)i);
        helpUp = Row(grid, "Fallen allies", HelpText, (t, i) => t.HelpUpAllies = i == 1);
        retreat = Row(grid, "Fall back", RetreatText, (t, i) => t.Retreat = (RetreatAt)i);
        heal = Row(grid, "Healing", HealText, (t, i) => t.Heal = (HealAt)i);
        save = Row(grid, "Energy", SaveText, (t, i) => t.SaveForCombos = i == 1);

        says = Ui.Label("", 10, Ui.Text);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(300, 30);
        column.AddChild(says);

        var hint = Ui.Label("Q / R: who     ← →: change     Esc: back", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Watch(PartyController controller) => party = controller;

    /// <summary>Opens on the first member the player isn't steering. <paramref name="onClosed"/> runs when it closes.</summary>
    public void Open(Action? onClosed = null)
    {
        if (party is null) return;
        closed = onClosed;
        var members = Members();
        member = Math.Max(0, members.FindIndex(m => m != party.Roster.Leader));
        if (!GetTree().Paused)
        {
            GetTree().Paused = true;
            pausedHere = true;
        }
        shade.Visible = true;
        Refresh();
        aggression.GrabFocus();
    }

    void Close()
    {
        shade.Visible = false;
        if (pausedHere) GetTree().Paused = false;
        pausedHere = false;
        var then = closed;
        closed = null;
        then?.Invoke();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e.IsActionPressed("switch_next") || e.IsActionPressed("switch_prev"))
        {
            var count = Members().Count;
            member = (member + (e.IsActionPressed("switch_next") ? 1 : -1) + count) % count;
            Refresh();
        }
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu") || e.IsActionPressed("tactics")) Close();
        else return;
        GetViewport().SetInputAsHandled();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen || party is null || !e.IsActionPressed("tactics") || Controls.IsLocked || GetTree().Paused) return;
        GetViewport().SetInputAsHandled();
        Open();
    }

    List<PartyMemberState> Members() => party?.Roster.Roster.ToList() ?? [];

    TacticsSettings Current => Members()[member].Tactics;

    void Refresh()
    {
        var members = Members();
        var m = members[member];
        var steering = m == party!.Roster.Leader ? "  (you're steering)" : "";
        who.Text = members.Count > 1 ? $"◀  {m.Def.Name}{steering}  ▶" : m.Def.Name;
        var t = m.Tactics;
        aggression.Index = (int)t.Aggression;
        target.Index = (int)t.Target;
        helpUp.Index = t.HelpUpAllies ? 1 : 0;
        retreat.Index = (int)t.Retreat;
        heal.Index = (int)t.Heal;
        save.Index = t.SaveForCombos ? 1 : 0;
        Describe();
    }

    void Describe()
    {
        var focused = GetViewport().GuiGetFocusOwner();
        says.Text =
            focused == target ? TargetText[target.Index].Says :
            focused == helpUp ? HelpText[helpUp.Index].Says :
            focused == retreat ? RetreatText[retreat.Index].Says :
            focused == heal ? HealText[heal.Index].Says :
            focused == save ? SaveText[save.Index].Says :
            AggressionText[aggression.Index].Says;
    }

    CycleButton Row(GridContainer grid, string label, (string Name, string Says)[] values, Action<TacticsSettings, int> set)
    {
        grid.AddChild(Ui.Label(label, 11));
        var button = new CycleButton { Options = values.Select(v => v.Name).ToArray(), CustomMinimumSize = new Vector2(150, 0) };
        button.Changed += i =>
        {
            set(Current, i);
            Describe();
        };
        button.FocusEntered += () => CallDeferred(MethodName.Describe);
        grid.AddChild(button);
        return button;
    }
}
