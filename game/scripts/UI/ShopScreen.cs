using Godot;
using TallTales.Core.Items;

namespace TallTales.Game;

/// <summary>A shop counter: what's for sale, what it costs, how many you have; buy one at a time.</summary>
public partial class ShopScreen : CanvasLayer
{
    ColorRect shade = null!;
    Label title = null!;
    Label money = null!;
    Label says = null!;
    VBoxContainer shelf = null!;
    PartyController? party;
    ShopDef? shop;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.45f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(340, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);
        title = Ui.Label("", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        money = Ui.Label("", 10, Ui.Accent);
        money.HorizontalAlignment = HorizontalAlignment.Right;
        column.AddChild(money);
        shelf = new VBoxContainer();
        shelf.AddThemeConstantOverride("separation", 1);
        column.AddChild(shelf);
        says = Ui.Label("", 10);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        says.CustomMinimumSize = new Vector2(320, 26);
        column.AddChild(says);
        var hint = Ui.Label("Interact: buy one     Esc: leave", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Watch(PartyController controller) => party = controller;

    public void Open(ShopDef which, Action? onClosed = null)
    {
        shop = which;
        closed = onClosed;
        title.Text = which.Name;
        shade.Visible = true;
        GetTree().Paused = true;
        Refresh(focus: 0);
    }

    void Refresh(int focus)
    {
        money.Text = $"Money: ${party!.Pack.Money}";
        foreach (var child in shelf.GetChildren()) child.QueueFree();
        var items = shop!.Items.Where(GameData.Items.Contains).Select(id => GameData.Items[id]).ToList();
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var index = i;
            var row = new Button { CustomMinimumSize = new Vector2(320, 18) };
            // Name, price and how many you have, in columns.
            var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
            line.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            (line.OffsetLeft, line.OffsetRight) = (8, -8);
            row.AddChild(line);
            var name = Ui.Label(item.Name, 10);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.AddChild(name);
            line.AddChild(Ui.Label($"${item.Price}", 10, Ui.Accent) is var price ? Width(price, 48) : null);
            line.AddChild(Width(Ui.Label($"have {party.Pack.Count(item.Id)}", 10, new Color(Ui.Text, 0.7f)), 52));
            row.FocusEntered += () => says.Text = $"{item.Text}  ({item.Effect}{Fits(item)})";
            row.Pressed += () => Buy(item, index);
            shelf.AddChild(row);
            if (i == focus) row.CallDeferred(Control.MethodName.GrabFocus);
        }
    }

    static Label Width(Label label, float width)
    {
        label.CustomMinimumSize = new Vector2(width, 0);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        return label;
    }

    /// <summary>Who can wear a piece of gear, when it's not everyone.</summary>
    static string Fits(ItemDef item) =>
        item.Users.Count == 0 ? "" : $"; for {string.Join(", ", item.Users.Select(u => GameData.Characters.Contains(u) ? GameData.Characters[u].Name : u))}";

    void Buy(ItemDef item, int index)
    {
        if (!party!.Pack.Buy(item))
        {
            says.Text = "You can't afford that.";
            return;
        }
        Refresh(index);
        says.Text = $"Bought {item.Name}.";
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || !(e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu"))) return;
        GetViewport().SetInputAsHandled();
        shade.Visible = false;
        GetTree().Paused = false;
        var then = closed;
        closed = null;
        then?.Invoke();
    }
}
