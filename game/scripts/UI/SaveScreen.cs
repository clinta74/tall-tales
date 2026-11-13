using Godot;
using TallTales.Core.Party;
using TallTales.Core.Save;

namespace TallTales.Game;

/// <summary>Three save slots: pick one to write to (at a campfire) or to load from (from the pause menu).</summary>
public partial class SaveScreen : CanvasLayer
{
    ColorRect shade = null!;
    Label title = null!;
    Label says = null!;
    VBoxContainer slots = null!;
    bool saving;
    Action<int>? save;
    Action<SaveData>? load;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 36;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), Visible = false };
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
        slots = new VBoxContainer();
        slots.AddThemeConstantOverride("separation", 3);
        column.AddChild(slots);
        says = Ui.Label("", 10);
        says.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(says);
    }

    /// <summary>Opens to write a save; <paramref name="onSave"/> does the writing for a slot.</summary>
    public void OpenToSave(Action<int> onSave, Action? onClosed = null)
    {
        (saving, save, load, closed) = (true, onSave, null, onClosed);
        Show("Save your journey");
    }

    public void OpenToLoad(Action<SaveData> onLoad, Action? onClosed = null)
    {
        (saving, save, load, closed) = (false, null, onLoad, onClosed);
        Show("Load a journey");
    }

    void Show(string heading)
    {
        title.Text = heading;
        says.Text = "";
        shade.Visible = true;
        GetTree().Paused = true;
        Refresh(focus: 0);
    }

    void Refresh(int focus)
    {
        foreach (var child in slots.GetChildren()) child.QueueFree();
        var buttons = new List<Button>();
        for (var slot = 1; slot <= SaveFiles.Slots; slot++)
        {
            var (saved, problem) = SaveFiles.Read(slot);
            var n = slot;
            var button = Button(Describe(slot, saved, problem), () => Choose(n, saved));
            slots.AddChild(button);
            buttons.Add(button);
        }
        var cancel = Button("Cancel", Close);
        slots.AddChild(cancel);
        buttons.Add(cancel);
        buttons[Math.Clamp(focus, 0, buttons.Count - 1)].CallDeferred(Control.MethodName.GrabFocus);
    }

    static string Describe(int slot, SaveData? saved, string? problem)
    {
        if (saved is null) return problem is null ? $"{slot}.  Empty" : $"{slot}.  Can't be read";
        var lead = saved.Members.FirstOrDefault(m => m.Id == CharacterBook.LeadId);
        var played = TimeSpan.FromSeconds(saved.PlaySeconds);
        return $"{slot}.  {saved.Place}   Lv{lead?.Level ?? 1}   {(int)played.TotalHours}:{played.Minutes:00}   {saved.SavedAt:MMM d, HH:mm}";
    }

    void Choose(int slot, SaveData? saved)
    {
        if (saving)
        {
            save?.Invoke(slot);
            says.Text = $"Saved to slot {slot}.";
            Refresh(slot - 1);
            return;
        }
        if (saved is null)
        {
            says.Text = "Nothing to load there.";
            return;
        }
        var then = load;
        Close();
        then?.Invoke(saved);
    }

    void Close()
    {
        shade.Visible = false;
        GetTree().Paused = false;
        var then = closed;
        closed = null;
        then?.Invoke();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || !(e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu"))) return;
        GetViewport().SetInputAsHandled();
        Close();
    }

    static Button Button(string text, Action pressed)
    {
        var button = new Button { Text = text, Alignment = HorizontalAlignment.Left, CustomMinimumSize = new Vector2(320, 0) };
        button.AddThemeFontSizeOverride("font_size", 10);
        button.Pressed += pressed;
        return button;
    }
}
