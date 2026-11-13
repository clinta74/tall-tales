using Godot;
using TallTales.Core.Items;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// The party screen, from the pause menu: one member at a time (Q / R to change who) with their
/// level and stats, their three gear slots (← → to change what's in each), and the pack's
/// consumables to use on them.
/// </summary>
public partial class PartyScreen : CanvasLayer
{
    static readonly GearSlot[] Slots = [GearSlot.Weapon, GearSlot.Armor, GearSlot.Charm];

    ColorRect shade = null!;
    Label who = null!;
    Label stats = null!;
    Label says = null!;
    VBoxContainer items = null!;
    readonly Dictionary<GearSlot, CycleButton> gear = new();
    readonly Dictionary<GearSlot, List<ItemDef?>> choices = new();
    PartyController? party;
    int member;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(360, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);
        who = Ui.Label("", 12, Ui.Accent);
        who.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(who);
        stats = Ui.Label("", 10);
        stats.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(stats);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 2);
        column.AddChild(grid);
        foreach (var slot in Slots)
        {
            grid.AddChild(Ui.Label(slot.ToString(), 11));
            var button = new CycleButton { CustomMinimumSize = new Vector2(200, 0) };
            var s = slot;
            button.Changed += i => Wear(s, i);
            button.FocusEntered += () => CallDeferred(MethodName.DescribeGear, (int)s);
            grid.AddChild(button);
            gear[slot] = button;
        }

        column.AddChild(Ui.Label("Pack", 11, Ui.Accent));
        items = new VBoxContainer();
        items.AddThemeConstantOverride("separation", 1);
        column.AddChild(items);
        says = Ui.Label("", 10);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(340, 26);
        column.AddChild(says);
        var hint = Ui.Label("Q / R: who     ← →: change gear     Interact: use item     Esc: back", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Watch(PartyController controller) => party = controller;

    PartyMemberState Current => party!.Roster.Roster[member];

    public void Open(Action? onClosed = null)
    {
        closed = onClosed;
        member = 0;
        shade.Visible = true;
        says.Text = "";
        Refresh();
        gear[GearSlot.Weapon].GrabFocus();
    }

    void Refresh()
    {
        var m = Current;
        var count = party!.Roster.Roster.Count;
        who.Text = count > 1 ? $"◀  {m.Def.Name}   Lv {m.Level}  ▶" : $"{m.Def.Name}   Lv {m.Level}";
        var toNext = m.XpToNext > 0 ? $"   XP {m.Xp}/{m.XpToNext}" : "";
        stats.Text = $"HP {m.Hp}/{m.MaxHp}   EN {m.Energy}/{m.MaxEnergy}   ATK {m.Attack}   DEF {m.Defense}{toNext}   ${party.Pack.Money}";

        foreach (var slot in Slots)
        {
            var wearing = m.Gear.GetValueOrDefault(slot);
            var options = new List<ItemDef?> { null };
            if (wearing is not null) options.Add(wearing);
            options.AddRange(party.Pack.Items.Select(i => GameData.Items.Contains(i.Id) ? GameData.Items[i.Id] : null)
                .Where(i => i is not null && i.Slot == slot && i.CanEquip(m.Id) && i != wearing));
            choices[slot] = options;
            gear[slot].Options = options.Select(i => i?.Name ?? "(none)").ToArray();
            gear[slot].Index = wearing is null ? 0 : 1;
        }

        foreach (var child in items.GetChildren()) child.QueueFree();
        var consumables = party.Pack.Items.Where(i => GameData.Items.Contains(i.Id) && !GameData.Items[i.Id].IsGear).ToList();
        if (consumables.Count == 0) items.AddChild(Ui.Label("Nothing to use.", 10, new Color(Ui.Text, 0.6f)));
        foreach (var (id, have) in consumables)
        {
            var item = GameData.Items[id];
            var button = new Button { Text = $"{item.Name}  ×{have}", Alignment = HorizontalAlignment.Left };
            button.AddThemeFontSizeOverride("font_size", 10);
            button.FocusEntered += () => says.Text = $"{item.Text}";
            button.Pressed += () => Use(item);
            items.AddChild(button);
        }
    }

    void Wear(GearSlot slot, int index)
    {
        var m = Current;
        var chosen = choices[slot][index];
        var wearing = m.Gear.GetValueOrDefault(slot);
        if (chosen == wearing) return;
        if (wearing is not null)
        {
            m.Unequip(slot);
            party!.Pack.Add(wearing.Id);
        }
        if (chosen is not null)
        {
            party!.Pack.Remove(chosen.Id);
            m.Equip(chosen);
        }
        Refresh();
        DescribeGear((int)slot);
    }

    void DescribeGear(int slot)
    {
        var item = Current.Gear.GetValueOrDefault((GearSlot)slot);
        says.Text = item is null ? "Nothing in this slot." : $"{item.Name}: {item.Effect}. {item.Text}";
    }

    void Use(ItemDef item)
    {
        var target = Current;
        var result = party!.UseItem(item, target);
        says.Text = !result.Used ? $"Can't: {result.Why}."
            : result.Revived ? $"{target.Def.Name} is back on their feet!"
            : $"{target.Def.Name}: {(result.Healed > 0 ? $"+{result.Healed} HP " : "")}{(result.Energy > 0 ? $"+{result.Energy} energy" : "")}";
        var text = says.Text;
        Refresh();
        says.Text = text;
        if (items.GetChildCount() > 0) items.GetChild<Control>(0).CallDeferred(Control.MethodName.GrabFocus);
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (e.IsActionPressed("switch_next") || e.IsActionPressed("switch_prev"))
        {
            var count = party!.Roster.Roster.Count;
            member = (member + (e.IsActionPressed("switch_next") ? 1 : -1) + count) % count;
            says.Text = "";
            Refresh();
        }
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu"))
        {
            shade.Visible = false;
            var then = closed;
            closed = null;
            then?.Invoke();
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
