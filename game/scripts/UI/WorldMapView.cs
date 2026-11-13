using Godot;
using TallTales.Core.World;

namespace TallTales.Game;

/// <summary>
/// Draws the world map: a rough outline of the country on parchment, the roads between regions,
/// and a marker for each region (gold if the road is open, grey if not, a red ring where the party
/// is, a white ring on the one picked).
/// </summary>
public partial class WorldMapView : Control
{
    static readonly Color Parchment = new("e8d8b0");
    static readonly Color Land = new("c8c08a");
    static readonly Color Coast = new("6a5a3a");
    static readonly Color Road = new("8a6a3a");
    static readonly Color OpenMarker = new("e8b830");
    static readonly Color ClosedMarker = new("8a8478");
    static readonly Color Here = new("c83a2a");
    static readonly Color Ink = new("3a2a1a");

    /// <summary>A hand-drawn, very approximate outline of the lower forty-eight, in 0..1 coordinates.</summary>
    static readonly Vector2[] Country =
    [
        new(0.05f, 0.12f), new(0.30f, 0.12f), new(0.55f, 0.12f), new(0.60f, 0.18f), new(0.66f, 0.14f), new(0.72f, 0.21f),
        new(0.78f, 0.19f), new(0.86f, 0.14f), new(0.94f, 0.08f), new(0.97f, 0.18f), new(0.91f, 0.29f), new(0.87f, 0.40f),
        new(0.85f, 0.50f), new(0.82f, 0.62f), new(0.80f, 0.72f), new(0.84f, 0.88f), new(0.80f, 0.92f), new(0.76f, 0.78f),
        new(0.68f, 0.77f), new(0.60f, 0.83f), new(0.52f, 0.80f), new(0.46f, 0.95f), new(0.40f, 0.86f), new(0.32f, 0.76f),
        new(0.22f, 0.72f), new(0.12f, 0.64f), new(0.06f, 0.50f), new(0.03f, 0.30f),
    ];

    public WorldAtlas Atlas { get; set; } = new();
    public Func<RegionDef, bool> IsOpen { get; set; } = _ => false;
    public string? Current { get; set; }
    public string? Selected { get; set; }

    public Vector2 PointOf(RegionDef region) => new(region.X * Size.X, region.Y * Size.Y);

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Parchment);
        var outline = Country.Select(p => new Vector2(p.X * Size.X, p.Y * Size.Y)).ToArray();
        DrawColoredPolygon(outline, Land);
        DrawPolyline([.. outline, outline[0]], Coast, 1.5f);

        foreach (var (from, to) in Atlas.Roads)
        {
            if (!Atlas.Contains(from) || !Atlas.Contains(to)) continue;
            var (a, b) = (Atlas[from], Atlas[to]);
            var colour = IsOpen(a) && IsOpen(b) ? Road : new Color(Road, 0.35f);
            DrawDashedLine(PointOf(a), PointOf(b), colour, 1.5f, 4);
        }

        var font = ThemeDB.FallbackFont;
        var pulse = 1 + 0.35f * Mathf.Sin(Time.GetTicksMsec() / 180f);
        foreach (var region in Atlas.Regions)
        {
            var at = PointOf(region);
            var open = IsOpen(region);
            DrawCircle(at, 5, Ink);
            DrawCircle(at, 4, open ? OpenMarker : ClosedMarker);
            if (region.Id == Current) DrawArc(at, 7 * pulse, 0, Mathf.Tau, 20, Here, 2);
            if (region.Id == Selected) DrawArc(at, 10, 0, Mathf.Tau, 24, Colors.White, 1.5f);
            var label = region.Name;
            var width = font.GetStringSize(label, HorizontalAlignment.Left, -1, 9).X;
            var where = at + new Vector2(-width / 2, -10);
            DrawString(font, where + Vector2.One, label, HorizontalAlignment.Left, -1, 9, new Color(Parchment, 0.9f));
            DrawString(font, where, label, HorizontalAlignment.Left, -1, 9, open ? Ink : new Color(Ink, 0.55f));
        }
    }
}
