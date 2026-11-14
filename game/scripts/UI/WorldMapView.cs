using Godot;
using TallTales.Core.World;

namespace TallTales.Game;

/// <summary>
/// Draws the world map: the engraved map of North America the art tool paints
/// (<c>assets/worldmap</c>), bigger than the screen and drifting to keep the picked region in view,
/// with the roads between regions and a marker for each (gold if the road is open, grey if not, a
/// red ring where the party is, a white ring on the one picked). Regions sit by longitude and
/// latitude, through the projection the picture was painted with.
/// </summary>
public partial class WorldMapView : Control
{
    const string Picture = "res://assets/worldmap/worldmap.png";
    const string Settings = "res://assets/worldmap/worldmap.json";

    static readonly Color Paper = new("ecdcb4");
    static readonly Color Road = new("6a4a2a");
    static readonly Color OpenMarker = new("d8a428");
    static readonly Color ClosedMarker = new("9a9080");
    static readonly Color Here = new("b8302a");
    static readonly Color Ink = new("34261a");

    static readonly Font Lettering = new SystemFont { FontNames = ["Times New Roman", "Georgia", "serif"], Antialiasing = TextServer.FontAntialiasing.Gray };

    readonly Texture2D map = GD.Load<Texture2D>(Picture);
    readonly MapProjection projection = MapProjection.Parse(Godot.FileAccess.GetFileAsString(Settings));
    Vector2 scroll = new(-1, -1);

    public WorldAtlas Atlas { get; set; } = new();
    public Func<RegionDef, bool> IsOpen { get; set; } = _ => false;
    public string? Current { get; set; }
    public string? Selected { get; set; }

    public WorldMapView() => ClipContents = true;

    /// <summary>Where a region sits on the whole picture, in its pixels.</summary>
    Vector2 OnMap(RegionDef region)
    {
        var (x, y) = projection.Project(region.Longitude, region.Latitude);
        return new Vector2((float)x * map.GetWidth(), (float)y * map.GetHeight());
    }

    /// <summary>Where a region's marker is drawn in this control, given the scroll.</summary>
    public Vector2 PointOf(RegionDef region) => OnMap(region) - scroll;

    /// <summary>Jumps the view to the picked region (when the map opens).</summary>
    public void Snap() => scroll = Target();

    Vector2 Target()
    {
        var focus = Selected is { } id && Atlas.Contains(id) ? OnMap(Atlas[id]) : new Vector2(map.GetWidth(), map.GetHeight()) / 2;
        var want = focus - Size / 2;
        return new Vector2(
            Mathf.Clamp(want.X, 0, Math.Max(0, map.GetWidth() - Size.X)),
            Mathf.Clamp(want.Y, 0, Math.Max(0, map.GetHeight() - Size.Y)));
    }

    public override void _Process(double delta)
    {
        if (scroll.X < 0) Snap();
        scroll = scroll.Lerp(Target(), (float)Math.Min(1, delta * 6));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var origin = new Vector2(Mathf.Round(scroll.X), Mathf.Round(scroll.Y));
        DrawTextureRectRegion(map, new Rect2(Vector2.Zero, Size), new Rect2(origin, Size));

        foreach (var (from, to) in Atlas.Roads)
        {
            if (!Atlas.Contains(from) || !Atlas.Contains(to)) continue;
            var (a, b) = (Atlas[from], Atlas[to]);
            var colour = IsOpen(a) && IsOpen(b) ? Road : new Color(Road, 0.3f);
            DrawDashedLine(OnMap(a) - origin, OnMap(b) - origin, colour, 1.5f, 3);
        }

        var pulse = 1 + 0.35f * Mathf.Sin(Time.GetTicksMsec() / 180f);
        // Names keep clear of every marker, and of each other.
        var taken = Atlas.Regions.Select(r => new Rect2(OnMap(r) - origin - new Vector2(6, 6), 12, 12)).ToList();
        foreach (var region in Atlas.Regions)
        {
            var at = OnMap(region) - origin;
            var open = IsOpen(region);
            DrawCircle(at, 5, Ink);
            DrawCircle(at, 3.5f, open ? OpenMarker : ClosedMarker);
            if (region.Id == Current) DrawArc(at, 8 * pulse, 0, Mathf.Tau, 20, Here, 2);
            if (region.Id == Selected) DrawArc(at, 11, 0, Mathf.Tau, 24, Ink, 1.5f);

            const int size = 13;
            var label = region.Name;
            var width = Lettering.GetStringSize(label, HorizontalAlignment.Left, -1, size).X;
            // Above the marker if there's room; otherwise below, right or left, wherever it doesn't
            // run into a name already lettered. Positions are the text's baseline.
            Vector2[] spots = [new(-width / 2, -9), new(-width / 2, 19), new(9, 4), new(-width - 9, 4)];
            var where = at + spots[0];
            foreach (var spot in spots)
            {
                var box = new Rect2(at + spot - new Vector2(1, size - 2), width + 2, size);
                if (taken.Any(t => t.Intersects(box))) continue;
                where = at + spot;
                break;
            }
            taken.Add(new Rect2(where - new Vector2(1, size - 2), width + 2, size));
            // A halo of paper behind the name, so it reads over the engraving.
            foreach (var nudge in new Vector2[] { new(-1, 0), new(1, 0), new(0, -1), new(0, 1) })
                DrawString(Lettering, where + nudge, label, HorizontalAlignment.Left, -1, size, new Color(Paper, 0.85f));
            DrawString(Lettering, where, label, HorizontalAlignment.Left, -1, size, open ? Ink : new Color(Ink, 0.55f));
        }
    }
}
