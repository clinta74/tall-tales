using Godot;
using TallTales.Core.World;

namespace TallTales.Game;

/// <summary>
/// The world map, opened by walking off a map onto the open road. The arrows hop to the nearest
/// region in that direction; interact travels there if the road is open. Closed regions can still
/// be picked to read about them.
/// </summary>
public partial class WorldMapScreen : CanvasLayer
{
    ColorRect shade = null!;
    WorldMapView view = null!;
    Label name = null!;
    Label says = null!;
    Action<RegionDef>? travel;
    Action? cancelled;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0.08f, 0.06f, 0.04f, 0.92f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        column.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (column.OffsetLeft, column.OffsetTop, column.OffsetRight, column.OffsetBottom) = (24, 10, -24, -10);
        shade.AddChild(column);

        var title = Ui.Label("The Tall Country", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        view = new WorldMapView { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(view);

        var info = new PanelContainer();
        info.AddThemeStyleboxOverride("panel", Ui.SmallWindow(highlighted: true));
        column.AddChild(info);
        var lines = new VBoxContainer();
        lines.AddThemeConstantOverride("separation", 1);
        info.AddChild(lines);
        name = Ui.Label("", 11, Ui.Accent);
        lines.AddChild(name);
        says = Ui.Label("", 10);
        says.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        lines.AddChild(says);
        var hint = Ui.Label("Arrows: pick a place     Interact: travel     Esc: stay here", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    /// <param name="current">The region the party is in.</param>
    /// <param name="onTravel">Called with the region chosen, once the screen has closed.</param>
    /// <param name="onCancel">Called if the player stays put.</param>
    public void Open(WorldAtlas atlas, string? current, Action<RegionDef> onTravel, Action onCancel)
    {
        view.Atlas = atlas;
        view.IsOpen = r => WorldAtlas.IsOpen(r, GameData.Flags);
        view.Current = current;
        view.Selected = current ?? atlas.Regions.FirstOrDefault()?.Id;
        travel = onTravel;
        cancelled = onCancel;
        shade.Visible = true;
        GetTree().Paused = true;
        view.Snap();
        Describe();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        var step = Direction(e);
        if (step != Vector2.Zero) Hop(step);
        else if (e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")) Go();
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu")) Close(stay: true);
        else return;
        GetViewport().SetInputAsHandled();
    }

    static Vector2 Direction(InputEvent e) =>
        e.IsActionPressed("ui_left", allowEcho: true) || e.IsActionPressed("move_left", allowEcho: true) ? Vector2.Left :
        e.IsActionPressed("ui_right", allowEcho: true) || e.IsActionPressed("move_right", allowEcho: true) ? Vector2.Right :
        e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true) ? Vector2.Up :
        e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true) ? Vector2.Down :
        Vector2.Zero;

    /// <summary>Moves the pick to the nearest region roughly in a direction.</summary>
    void Hop(Vector2 direction)
    {
        if (view.Selected is not { } id) return;
        var from = view.PointOf(view.Atlas[id]);
        var next = view.Atlas.Regions
            .Where(r => r.Id != id)
            .Select(r => (Region: r, Offset: view.PointOf(r) - from))
            .Where(c => c.Offset.Normalized().Dot(direction) > 0.4f)
            // Prefer what's straight ahead over what's nearer but off to the side.
            .OrderBy(c => c.Offset.Length() * (2 - c.Offset.Normalized().Dot(direction)))
            .Select(c => c.Region)
            .FirstOrDefault();
        if (next is null) return;
        view.Selected = next.Id;
        Describe();
    }

    void Describe()
    {
        if (view.Selected is not { } id) return;
        var region = view.Atlas[id];
        name.Text = region.Name;
        var status = region.Id == view.Current ? "You're here."
            : WorldAtlas.IsOpen(region, GameData.Flags) ? "The road is open."
            : region.Coming ? "Nobody's found the way there yet."
            : "The road there isn't open yet.";
        says.Text = $"{region.Text}  {status}";
    }

    void Go()
    {
        if (view.Selected is not { } id) return;
        var region = view.Atlas[id];
        if (region.Id == view.Current)
        {
            Close(stay: true);
            return;
        }
        if (!WorldAtlas.IsOpen(region, GameData.Flags)) return;
        var then = travel;
        Close(stay: false);
        then?.Invoke(region);
    }

    void Close(bool stay)
    {
        shade.Visible = false;
        GetTree().Paused = false;
        var back = cancelled;
        (travel, cancelled) = (null, null);
        if (stay) back?.Invoke();
    }
}
