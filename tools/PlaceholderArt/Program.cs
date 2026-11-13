using PlaceholderArt;
using TallTales.Core.Maps;
using TallTales.Core.Movement;

// Draws the placeholder tileset, character sheets and props into game/assets. Rerun it after
// changing a drawing; it overwrites what's there, so hand-painted replacements should live under
// a different name.
//   dotnet run --project tools/PlaceholderArt -- game/assets

var root = args.Length > 0 ? args[0] : Path.Combine("game", "assets");
const int Tile = 16;

var tileset = new Canvas(Tile * Enum.GetValues<TileKind>().Length, Tile);
foreach (var kind in Enum.GetValues<TileKind>())
    tileset.Stamp(Tiles.Draw(kind), (int)kind * Tile, 0);
tileset.Outline(Palette.Outline, Tile, Tile);
Save(tileset, "tilesets/field.png");

foreach (var (name, look) in Looks.All)
    Save(Characters.Sheet(look), $"sprites/characters/{name}.png");

Save(Critters.Jackalope(), "sprites/characters/jackalope.png");
Save(Critters.Babe(), "sprites/characters/babe.png");
Save(Critters.Hodag(), "sprites/characters/hodag.png");
Save(Critters.WampusCat(), "sprites/characters/wampus_cat.png");
Save(Critters.SteamDrill(), "sprites/characters/steam_drill.png");

Save(Props.Sheet(), "sprites/props/props.png");

void Save(Canvas canvas, string path)
{
    var full = Path.Combine(root, path);
    canvas.SavePng(full);
    Console.WriteLine($"{full} ({canvas.Width}x{canvas.Height})");
}

static class Palette
{
    public static readonly Rgba Outline = Rgba.Hex("#20160e");
    public static readonly Rgba Grass = Rgba.Hex("#5c9e3f");
    public static readonly Rgba Wood = Rgba.Hex("#8b5a2b");
    public static readonly Rgba Bark = Rgba.Hex("#7a4e2a");
    public static readonly Rgba Gold = Rgba.Hex("#e0c050");
    public static readonly Rgba Eye = Rgba.Hex("#2a1a10");
    public static readonly Rgba EyeWhite = Rgba.Hex("#f4f0e6");

    /// <summary>A fixed pseudo-random value in [0, 1) for a pixel, so tiles look hand-speckled but come out the same every run.</summary>
    public static float Noise(int x, int y, int seed)
    {
        var h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0x1000000;
    }
}

static class Tiles
{
    public static Canvas Draw(TileKind kind)
    {
        var c = new Canvas(16, 16);
        switch (kind)
        {
            case TileKind.Grass: Grass(c); break;
            case TileKind.Path: Speckle(c, Rgba.Hex("#c8a36a"), 2); break;
            case TileKind.Flowers: Flowers(c); break;
            case TileKind.Water: Water(c); break;
            case TileKind.Bridge: Planks(c, Rgba.Hex("#a7743f"), horizontal: true, rails: true); break;
            case TileKind.Floor: Planks(c, Rgba.Hex("#b78a52"), horizontal: false, rails: false); break;
            case TileKind.Tree: Tree(c); break;
            case TileKind.Bush: Bush(c); break;
            case TileKind.Stump: Stump(c); break;
            case TileKind.Fence: Fence(c); break;
            case TileKind.Wall: Logs(c); break;
            case TileKind.Roof: Roof(c); break;
            case TileKind.Door: Door(c); break;
            case TileKind.Rock: Rock(c); break;
            case TileKind.Rail: Rail(c, vertical: true); break;
            case TileKind.RailSide: Rail(c, vertical: false); break;
            case TileKind.Stone: Speckle(c, Rgba.Hex("#6e6a64"), 8); break;
            case TileKind.Cliff: Cliff(c); break;
        }
        return c;
    }

    static void Speckle(Canvas c, Rgba baseColor, int seed)
    {
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
            {
                var n = Palette.Noise(x, y, seed);
                c[x, y] = n < 0.1f ? baseColor.Shade(-0.15f) : n > 0.94f ? baseColor.Shade(0.15f) : baseColor;
            }
    }

    static void Grass(Canvas c)
    {
        Speckle(c, Palette.Grass, 1);
        // Short blades: a dark pixel with a light one above it.
        for (var y = 1; y < 16; y++)
            for (var x = 0; x < 16; x++)
                if (Palette.Noise(x, y, 11) < 0.04f)
                {
                    c[x, y] = Palette.Grass.Shade(-0.25f);
                    c[x, y - 1] = Palette.Grass.Shade(0.2f);
                }
    }

    static void Flowers(Canvas c)
    {
        Grass(c);
        Rgba[] petals = [Rgba.Hex("#e04848"), Rgba.Hex("#f0d040"), Rgba.Hex("#f4f4f4")];
        (int X, int Y)[] spots = [(3, 3), (11, 2), (7, 8), (13, 11), (3, 12)];
        for (var i = 0; i < spots.Length; i++)
        {
            var (x, y) = spots[i];
            var p = petals[i % petals.Length];
            c[x - 1, y] = p; c[x + 1, y] = p; c[x, y - 1] = p; c[x, y + 1] = p;
            c[x, y] = petals[1].Shade(-0.2f);
        }
    }

    static void Water(Canvas c)
    {
        var water = Rgba.Hex("#3b6fc4");
        Speckle(c, water, 3);
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
                if ((y + x / 4 % 2 * 3) % 6 == 0 && x % 8 < 4) c[x, y] = water.Shade(0.3f);
    }

    static void Planks(Canvas c, Rgba wood, bool horizontal, bool rails)
    {
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
            {
                var along = horizontal ? y : x;
                var plank = along / 4;
                var color = wood.Shade((Palette.Noise(plank, 0, 5) - 0.5f) * 0.2f);
                c[x, y] = along % 4 == 3 ? wood.Shade(-0.35f) : color;
            }
        if (!rails) return;
        c.Rect(0, 0, 1, 16, wood.Shade(-0.5f));
        c.Rect(15, 0, 1, 16, wood.Shade(-0.5f));
    }

    static void Tree(Canvas c)
    {
        var leaf = Rgba.Hex("#2f7a32");
        c.Rect(6, 11, 4, 5, Palette.Bark);
        c.Rect(6, 11, 1, 5, Palette.Bark.Shade(-0.25f));
        c.Ellipse(8, 6.5f, 7, 6.5f, leaf);
        for (var y = 9; y < 13; y++)
            for (var x = 0; x < 16; x++)
                if (c[x, y] == leaf) c[x, y] = leaf.Shade(-0.2f);
        c.Ellipse(6, 4.5f, 3.5f, 2.5f, leaf.Shade(0.2f));
        c[5, 3] = leaf.Shade(0.4f);
    }

    static void Bush(Canvas c)
    {
        var leaf = Rgba.Hex("#3d8a3a");
        c.Ellipse(8, 10, 7, 5.5f, leaf);
        c.Ellipse(6, 8, 3, 2, leaf.Shade(0.2f));
        c[10, 10] = Rgba.Hex("#d04040");
        c[5, 12] = Rgba.Hex("#d04040");
        c[12, 8] = Rgba.Hex("#d04040");
    }

    static void Stump(Canvas c)
    {
        c.Ellipse(8, 14, 5, 2, Palette.Bark.Shade(-0.2f));
        c.Rect(3, 9, 10, 5, Palette.Bark);
        c.Ellipse(8, 9, 5, 2.5f, Rgba.Hex("#c9a06a"));
        c.Ellipse(8, 9, 3, 1.5f, Rgba.Hex("#b38654"));
        c[8, 9] = Rgba.Hex("#9c7040");
    }

    static void Fence(Canvas c)
    {
        var rail = Rgba.Hex("#b07d48");
        c.Rect(0, 6, 16, 2, rail);
        c.Rect(0, 11, 16, 2, rail);
        c.Rect(0, 7, 16, 1, rail.Shade(-0.25f));
        c.Rect(0, 12, 16, 1, rail.Shade(-0.25f));
        foreach (var x in new[] { 2, 11 })
        {
            c.Rect(x, 4, 3, 11, Rgba.Hex("#9a6a3a"));
            c.Rect(x, 4, 3, 1, Rgba.Hex("#9a6a3a").Shade(0.25f));
        }
    }

    static void Logs(Canvas c)
    {
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
                c[x, y] = (y % 4) switch
                {
                    0 => Palette.Wood.Shade(0.15f),
                    3 => Palette.Wood.Shade(-0.4f),
                    _ => Palette.Noise(x, y, 7) < 0.1f ? Palette.Wood.Shade(-0.15f) : Palette.Wood,
                };
    }

    static void Roof(Canvas c)
    {
        var shingle = Rgba.Hex("#9c3b2e");
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
            {
                var band = y / 4;
                var gap = (x + band % 2 * 3) % 6 == 0;
                c[x, y] = y % 4 == 3 ? shingle.Shade(-0.4f) : gap ? shingle.Shade(-0.25f) : y % 4 == 0 ? shingle.Shade(0.15f) : shingle;
            }
    }

    static void Door(Canvas c)
    {
        Logs(c);
        var door = Rgba.Hex("#6b4423");
        c.Rect(3, 1, 10, 15, door.Shade(-0.4f));
        c.Rect(4, 2, 8, 14, door);
        c.Rect(7, 2, 1, 14, door.Shade(-0.3f));
        c[10, 9] = Palette.Gold;
    }

    /// <summary>Two steel rails on wooden ties over gravel.</summary>
    static void Rail(Canvas c, bool vertical)
    {
        Speckle(c, Rgba.Hex("#8a8278"), 12);
        var tie = Rgba.Hex("#6a4a2a");
        var steel = Rgba.Hex("#b8bcc4");
        for (var i = 1; i < 16; i += 4)
        {
            if (vertical) c.Rect(1, i, 14, 2, tie); else c.Rect(i, 1, 2, 14, tie);
        }
        foreach (var at in new[] { 4, 11 })
        {
            if (vertical) { c.Rect(at, 0, 1, 16, steel); c.Rect(at + 1, 0, 1, 16, steel.Shade(-0.35f)); }
            else { c.Rect(0, at, 16, 1, steel); c.Rect(0, at + 1, 16, 1, steel.Shade(-0.35f)); }
        }
    }

    /// <summary>A sheer face of layered rock.</summary>
    static void Cliff(Canvas c)
    {
        var rock = Rgba.Hex("#5a5048");
        Speckle(c, rock, 14);
        for (var y = 3; y < 16; y += 5)
            for (var x = 0; x < 16; x++)
                if (Palette.Noise(x, y, 15) < 0.7f) c[x, y] = rock.Shade(-0.35f);
        for (var x = 0; x < 16; x += 6) c[x + (int)(Palette.Noise(x, 0, 16) * 3), 1] = rock.Shade(0.25f);
    }

    static void Rock(Canvas c)
    {
        var stone = Rgba.Hex("#8a8a8a");
        c.Ellipse(8, 10, 6.5f, 5, stone);
        for (var y = 12; y < 16; y++)
            for (var x = 0; x < 16; x++)
                if (c[x, y] == stone) c[x, y] = stone.Shade(-0.25f);
        c.Ellipse(6, 8, 3, 2, stone.Shade(0.25f));
    }
}

/// <param name="EyeWhites">Draws the whites of the eyes, so they read on darker skin.</param>
record Look(Rgba Skin, Rgba Hair, Rgba Shirt, Rgba Pants, Rgba Shoes, Rgba? Hat = null, Rgba? Beard = null, bool LongHair = false, bool Plaid = false,
    bool EyeWhites = false);

static class Looks
{
    public static readonly (string Name, Look Look)[] All =
    [
        ("lead", new Look(Rgba.Hex("#e8b88a"), Rgba.Hex("#6b3e1f"), Rgba.Hex("#3f6fb5"), Rgba.Hex("#5a4632"), Rgba.Hex("#3a2616"), Hat: Rgba.Hex("#b88a4a"))),
        ("elder", new Look(Rgba.Hex("#d9a77a"), Rgba.Hex("#e8e8e8"), Rgba.Hex("#5f8a4a"), Rgba.Hex("#4a4a5a"), Rgba.Hex("#2a2a2a"), Beard: Rgba.Hex("#e8e8e8"))),
        ("farmer", new Look(Rgba.Hex("#c98b5a"), Rgba.Hex("#3a2414"), Rgba.Hex("#c94a3a"), Rgba.Hex("#4a6aa0"), Rgba.Hex("#3a2616"), Hat: Rgba.Hex("#e0c070"))),
        ("lumberjack", new Look(Rgba.Hex("#e0a878"), Rgba.Hex("#4a2a14"), Rgba.Hex("#b83a2a"), Rgba.Hex("#3a4a6a"), Rgba.Hex("#2a1a0e"), Hat: Rgba.Hex("#2a3a5a"), Beard: Rgba.Hex("#5a3418"))),
        ("paul", new Look(Rgba.Hex("#e0a070"), Rgba.Hex("#1e1410"), Rgba.Hex("#c83232"), Rgba.Hex("#34508c"), Rgba.Hex("#2a1a0e"),
            Hat: Rgba.Hex("#c83232"), Beard: Rgba.Hex("#1e1410"), Plaid: true)),
        ("storekeeper", new Look(Rgba.Hex("#f0c49a"), Rgba.Hex("#8a4a2a"), Rgba.Hex("#7a4a9a"), Rgba.Hex("#4a3a5a"), Rgba.Hex("#2a1a10"), LongHair: true)),
        ("cook", new Look(Rgba.Hex("#e8b88a"), Rgba.Hex("#5a3a1a"), Rgba.Hex("#eeeae0"), Rgba.Hex("#6a5a4a"), Rgba.Hex("#2a1a10"),
            Hat: Rgba.Hex("#f6f4ee"), Beard: Rgba.Hex("#5a3a1a"))),
        ("john_henry", new Look(Rgba.Hex("#5a3824"), Rgba.Hex("#1a1410"), Rgba.Hex("#ece8dc"), Rgba.Hex("#34508c"), Rgba.Hex("#2a1a10"), EyeWhites: true)),
        ("polly_ann", new Look(Rgba.Hex("#6b4428"), Rgba.Hex("#1a1410"), Rgba.Hex("#b8405a"), Rgba.Hex("#4a2a3a"), Rgba.Hex("#2a1a10"), LongHair: true, EyeWhites: true)),
        ("kid", new Look(Rgba.Hex("#f0c49a"), Rgba.Hex("#d8a040"), Rgba.Hex("#e0a030"), Rgba.Hex("#6a4a8a"), Rgba.Hex("#3a2616"), LongHair: true)),
    ];
}

/// <summary>
/// Character sheets are 4 columns of walk frames (stand, step, stand, other step) by 4 rows of
/// facing, in <see cref="Facing"/> order. Frames are 16x24 with the feet on the bottom rows.
/// </summary>
static class Characters
{
    public const int Width = 16, Height = 24;

    public static Canvas Sheet(Look look)
    {
        var sheet = new Canvas(Width * 4, Height * 4);
        foreach (var facing in Enum.GetValues<Facing>())
            for (var frame = 0; frame < 4; frame++)
            {
                // Right is Left mirrored, with the steps swapped so the front foot still leads.
                var cell = facing == Facing.Right ? Frame(look, Facing.Left, frame) : Frame(look, facing, frame);
                sheet.Stamp(cell, frame * Width, (int)facing * Height, mirror: facing == Facing.Right);
            }
        sheet.Outline(Palette.Outline, Width, Height);
        return sheet;
    }

    static Canvas Frame(Look l, Facing facing, int frame)
    {
        var c = new Canvas(Width, Height);
        var step = frame switch { 1 => -1, 3 => 1, _ => 0 }; // which foot is forward
        if (facing == Facing.Left) SideBody(c, l, step); else FrontBody(c, l, step);
        Head(c, l, facing);
        return c;
    }

    static void FrontBody(Canvas c, Look l, int step)
    {
        // Legs: the lifted leg is a pixel shorter.
        c.Rect(5, 18, 3, step < 0 ? 2 : 3, l.Pants);
        c.Rect(8, 18, 3, step > 0 ? 2 : 3, l.Pants);
        c.Rect(5, step < 0 ? 20 : 21, 3, 2, l.Shoes);
        c.Rect(8, step > 0 ? 20 : 21, 3, 2, l.Shoes);

        c.Rect(4, 11, 8, 7, l.Shirt);
        c.Rect(4, 11, 1, 7, l.Shirt.Shade(-0.2f));
        c.Rect(11, 11, 1, 7, l.Shirt.Shade(-0.2f));
        c.Rect(4, 17, 8, 1, l.Pants.Shade(-0.3f)); // belt
        if (l.Plaid) Plaid(c, 4, 11, 8, 6, l.Shirt);

        // Arms swing opposite to the legs.
        c.Rect(3, 11 + Math.Max(step, 0), 1, 5, l.Shirt.Shade(-0.3f));
        c[3, 16 + Math.Max(step, 0)] = l.Skin;
        c.Rect(12, 11 + Math.Max(-step, 0), 1, 5, l.Shirt.Shade(-0.3f));
        c[12, 16 + Math.Max(-step, 0)] = l.Skin;
    }

    static void SideBody(Canvas c, Look l, int step)
    {
        if (step == 0)
        {
            c.Rect(6, 18, 4, 3, l.Pants);
            c.Rect(5, 21, 5, 2, l.Shoes);
        }
        else
        {
            var (front, back) = step < 0 ? (4, 8) : (7, 5);
            c.Rect(back, 18, 3, 3, l.Pants.Shade(-0.2f));
            c.Rect(back, 21, 3, 2, l.Shoes.Shade(-0.2f));
            c.Rect(front, 18, 3, 3, l.Pants);
            c.Rect(front - 1, 21, 4, 2, l.Shoes);
        }

        c.Rect(5, 11, 6, 7, l.Shirt);
        c.Rect(10, 11, 1, 7, l.Shirt.Shade(-0.2f));
        c.Rect(5, 17, 6, 1, l.Pants.Shade(-0.3f));
        if (l.Plaid) Plaid(c, 5, 11, 6, 6, l.Shirt);
        var arm = 7 + step;
        c.Rect(arm, 12, 2, 4, l.Shirt.Shade(-0.3f));
        c.Rect(arm, 16, 2, 1, l.Skin);
    }

    /// <summary>Dark checks over a shirt: a lumberjack's flannel.</summary>
    static void Plaid(Canvas c, int x, int y, int w, int h, Rgba shirt)
    {
        for (var j = y; j < y + h; j++)
            for (var i = x; i < x + w; i++)
                if ((i - x) % 3 == 1 || (j - y) % 3 == 1) c[i, j] = shirt.Shade((i - x) % 3 == 1 && (j - y) % 3 == 1 ? -0.55f : -0.3f);
    }

    static void Head(Canvas c, Look l, Facing facing)
    {
        c.Rect(4, 3, 8, 8, l.Skin);
        switch (facing)
        {
            case Facing.Down:
                c.Rect(4, 3, 8, 2, l.Hair);
                c.Rect(4, 5, 1, l.LongHair ? 6 : 2, l.Hair);
                c.Rect(11, 5, 1, l.LongHair ? 6 : 2, l.Hair);
                c[6, 7] = Palette.Eye;
                c[9, 7] = Palette.Eye;
                if (l.EyeWhites)
                {
                    c[5, 7] = Palette.EyeWhite;
                    c[10, 7] = Palette.EyeWhite;
                }
                if (l.Beard is { } beard) c.Rect(5, 8, 6, 3, beard);
                break;
            case Facing.Up:
                c.Rect(4, 3, 8, l.LongHair ? 9 : 7, l.Hair);
                c.Rect(5, 3, 6, 1, l.Hair.Shade(0.2f));
                break;
            case Facing.Left:
                c.Rect(4, 3, 8, 2, l.Hair);
                c.Rect(8, 5, 4, l.LongHair ? 6 : 4, l.Hair);
                c[5, 7] = Palette.Eye;
                if (l.EyeWhites) c[4, 7] = Palette.EyeWhite;
                c[3, 7] = l.Skin; // nose
                if (l.Beard is { } sideBeard) c.Rect(4, 8, 4, 3, sideBeard);
                break;
        }

        if (l.Hat is not { } hat) return;
        c.Rect(5, 1, 6, 2, hat);
        c.Rect(5, 2, 6, 1, hat.Shade(-0.35f));
        c.Rect(2, 3, 12, 1, hat.Shade(-0.15f));
    }
}

/// <summary>
/// Fearsome critters, on the same 16x24 sheet layout as people so the same sprite code plays them.
/// Walk frames 1 and 3 are mid-hop.
/// </summary>
static class Critters
{
    public static Canvas Jackalope()
    {
        var sheet = new Canvas(Characters.Width * 4, Characters.Height * 4);
        foreach (var facing in Enum.GetValues<Facing>())
            for (var frame = 0; frame < 4; frame++)
            {
                var side = facing is Facing.Left or Facing.Right;
                var cell = new Canvas(Characters.Width, Characters.Height);
                var hop = frame % 2 == 1;
                if (side) JackalopeSide(cell, hop); else JackalopeFront(cell, facing == Facing.Up, hop);
                sheet.Stamp(cell, frame * Characters.Width, (int)facing * Characters.Height, mirror: facing == Facing.Right);
            }
        sheet.Outline(Palette.Outline, Characters.Width, Characters.Height);
        return sheet;
    }

    /// <summary>Sheets for four-legged critters: front and back views share one drawing, side views another.</summary>
    static Canvas Sheet(Action<Canvas, bool, bool> front, Action<Canvas, bool> side)
    {
        var sheet = new Canvas(Characters.Width * 4, Characters.Height * 4);
        foreach (var facing in Enum.GetValues<Facing>())
            for (var frame = 0; frame < 4; frame++)
            {
                var cell = new Canvas(Characters.Width, Characters.Height);
                var step = frame % 2 == 1;
                if (facing is Facing.Left or Facing.Right) side(cell, step); else front(cell, facing == Facing.Up, step);
                sheet.Stamp(cell, frame * Characters.Width, (int)facing * Characters.Height, mirror: facing == Facing.Right);
            }
        sheet.Outline(Palette.Outline, Characters.Width, Characters.Height);
        return sheet;
    }

    static readonly Rgba Blue = Rgba.Hex("#4f7fe0");
    static readonly Rgba Horn = Rgba.Hex("#f0e6c8");

    /// <summary>Babe the Blue Ox.</summary>
    public static Canvas Babe() => Sheet(BabeFront, BabeSide);

    static void BabeFront(Canvas c, bool back, bool step)
    {
        c.Rect(4, 20, 2, step ? 3 : 4, Blue.Shade(-0.3f));
        c.Rect(10, 20, 2, step ? 4 : 3, Blue.Shade(-0.3f));
        c.Ellipse(8, 17, 6, 4.5f, Blue);
        if (back)
        {
            c.Rect(7, 14, 2, 6, Blue.Shade(-0.15f));
            c[8, 21] = Blue.Shade(-0.5f);
            c.Rect(1, 9, 3, 1, Horn);
            c.Rect(12, 9, 3, 1, Horn);
            return;
        }
        c.Ellipse(8, 12.5f, 4, 3.5f, Blue.Shade(0.15f));
        c.Ellipse(8, 15, 2.6f, 1.6f, Rgba.Hex("#a8c4f0"));
        c[7, 15] = Palette.Eye;
        c[9, 15] = Palette.Eye;
        c[6, 11] = Palette.Eye;
        c[10, 11] = Palette.Eye;
        c.Rect(1, 9, 4, 1, Horn);
        c.Rect(11, 9, 4, 1, Horn);
        c[1, 8] = Horn;
        c[14, 8] = Horn;
    }

    static void BabeSide(Canvas c, bool step)
    {
        foreach (var (x, lifted) in new[] { (4, step), (6, !step), (11, !step), (13, step) })
            c.Rect(x, 20, 2, lifted ? 3 : 4, Blue.Shade(-0.3f));
        c.Ellipse(9.5f, 17, 6.5f, 4, Blue);
        c.Ellipse(9.5f, 19, 5, 1.5f, Blue.Shade(-0.15f));
        c.Ellipse(3.5f, 14, 3, 3, Blue.Shade(0.15f));
        c.Ellipse(1.5f, 15.5f, 1.8f, 1.5f, Rgba.Hex("#a8c4f0"));
        c[3, 13] = Palette.Eye;
        c.Rect(3, 10, 3, 1, Horn);
        c[2, 9] = Horn;
        c.Rect(15, 15, 1, 4, Blue.Shade(-0.3f));
    }

    static readonly Rgba Hide = Rgba.Hex("#3e5a2c");
    static readonly Rgba Spike = Rgba.Hex("#f2eedc");
    static readonly Rgba RedEye = Rgba.Hex("#ff4a2a");

    /// <summary>The hodag: horned, spiked down the back, and grinning.</summary>
    public static Canvas Hodag() => Sheet(HodagFront, HodagSide);

    static void HodagFront(Canvas c, bool back, bool step)
    {
        c.Rect(3, 20, 3, step ? 3 : 4, Hide.Shade(-0.3f));
        c.Rect(10, 20, 3, step ? 4 : 3, Hide.Shade(-0.3f));
        c.Ellipse(8, 17, 7, 5, Hide);
        if (back)
        {
            foreach (var y in new[] { 11, 14, 17 }) { c[8, y] = Spike; c[7, y + 1] = Spike; c[9, y + 1] = Spike; }
            c.Rect(2, 7, 2, 2, Spike);
            c.Rect(12, 7, 2, 2, Spike);
            return;
        }
        c.Ellipse(8, 12.5f, 5, 4, Hide.Shade(0.12f));
        c.Rect(4, 14, 9, 2, Rgba.Hex("#2a1210"));
        for (var x = 4; x < 13; x += 2) { c[x, 14] = Spike; c[x + 1, 15] = Spike; }
        c[6, 11] = RedEye;
        c[10, 11] = RedEye;
        c.Rect(2, 7, 2, 2, Spike);
        c.Rect(12, 7, 2, 2, Spike);
        c[3, 9] = Spike;
        c[12, 9] = Spike;
        c[8, 8] = Spike;
        c[7, 9] = Spike;
        c[9, 9] = Spike;
    }

    static void HodagSide(Canvas c, bool step)
    {
        foreach (var (x, lifted) in new[] { (4, step), (7, !step), (11, !step), (13, step) })
            c.Rect(x, 20, 2, lifted ? 3 : 4, Hide.Shade(-0.3f));
        c.Ellipse(9.5f, 17, 6.5f, 4.5f, Hide);
        c.Rect(14, 17, 2, 2, Hide.Shade(-0.1f));
        c[15, 16] = Spike;
        foreach (var x in new[] { 6, 9, 12 }) { c[x, 12] = Spike; c[x - 1, 13] = Spike; c[x + 1, 13] = Spike; }
        c.Ellipse(3.5f, 15, 3.5f, 3, Hide.Shade(0.12f));
        c.Rect(0, 16, 6, 2, Rgba.Hex("#2a1210"));
        for (var x = 0; x < 6; x += 2) c[x, 16] = Spike;
        c[3, 14] = RedEye;
        c.Rect(4, 10, 1, 3, Spike);
        c[3, 10] = Spike;
    }

    static readonly Rgba Panther = Rgba.Hex("#2c2a34");
    static readonly Rgba CatEye = Rgba.Hex("#f0e040");

    /// <summary>The wampus cat: a black mountain cat with lamp-yellow eyes.</summary>
    public static Canvas WampusCat() => Sheet(CatFront, CatSide);

    static void CatFront(Canvas c, bool back, bool step)
    {
        c.Rect(4, 20, 2, step ? 3 : 4, Panther.Shade(-0.2f));
        c.Rect(10, 20, 2, step ? 4 : 3, Panther.Shade(-0.2f));
        c.Ellipse(8, 17.5f, 5, 4, Panther);
        c.Ellipse(8, 12.5f, 4, 3.5f, Panther.Shade(0.08f));
        c.Rect(4, 8, 2, 3, Panther);
        c.Rect(10, 8, 2, 3, Panther);
        if (back)
        {
            c.Rect(12, 13, 2, 7, Panther.Shade(0.1f));
            c.Rect(13, 11, 2, 2, Panther.Shade(0.1f));
            return;
        }
        c[6, 12] = CatEye;
        c[10, 12] = CatEye;
        c[8, 14] = Rgba.Hex("#e08a8a");
    }

    static void CatSide(Canvas c, bool step)
    {
        foreach (var (x, lifted) in new[] { (4, step), (6, !step), (11, !step), (13, step) })
            c.Rect(x, 20, 2, lifted ? 3 : 4, Panther.Shade(-0.2f));
        c.Ellipse(9.5f, 17, 6, 3.5f, Panther);
        c.Ellipse(4, 14, 3.2f, 3, Panther.Shade(0.08f));
        c.Rect(3, 10, 2, 2, Panther);
        c[2, 14] = CatEye;
        c.Rect(15, 12, 1, 6, Panther.Shade(0.1f));
        c.Rect(14, 11, 2, 1, Panther.Shade(0.1f));
    }

    static readonly Rgba Iron = Rgba.Hex("#5c6470");
    static readonly Rgba Brass = Rgba.Hex("#c8a040");

    /// <summary>The runaway steam drill: a boiler on wheels with a drill bit out front.</summary>
    public static Canvas SteamDrill() => Sheet(DrillFront, DrillSide);

    static void DrillFront(Canvas c, bool back, bool step)
    {
        c.Ellipse(4, 21, 2.5f, 2.5f, Rgba.Hex("#2a2a2e"));
        c.Ellipse(12, 21, 2.5f, 2.5f, Rgba.Hex("#2a2a2e"));
        c[4, step ? 20 : 22] = Brass;
        c[12, step ? 22 : 20] = Brass;
        c.Rect(2, 11, 12, 9, Iron);
        c.Rect(2, 14, 12, 1, Brass);
        c.Rect(6, 4, 4, 7, Iron.Shade(-0.25f));
        c.Rect(5, 3, 6, 1, Iron.Shade(-0.4f));
        if (back) return;
        c.Ellipse(8, 16.5f, 3.5f, 3, Rgba.Hex("#9aa0aa"));
        c.Rect(7, 15, 2, 3, Rgba.Hex("#e8ecf0"));
        c[5, 12] = Rgba.Hex("#ff6a2a");
        c[10, 12] = Rgba.Hex("#ff6a2a");
    }

    static void DrillSide(Canvas c, bool step)
    {
        c.Ellipse(5, 21, 2.5f, 2.5f, Rgba.Hex("#2a2a2e"));
        c.Ellipse(12, 21, 2.5f, 2.5f, Rgba.Hex("#2a2a2e"));
        c[5, step ? 20 : 22] = Brass;
        c[12, step ? 22 : 20] = Brass;
        c.Rect(4, 12, 11, 8, Iron);
        c.Rect(4, 15, 11, 1, Brass);
        c.Rect(11, 5, 3, 7, Iron.Shade(-0.25f));
        // The drill bit, pointing the way it faces.
        c.Rect(0, 15, 4, 3, Rgba.Hex("#b8bec8"));
        c[0, 16] = Rgba.Hex("#e8ecf0");
        c[1, 14] = Rgba.Hex("#b8bec8");
        c[1, 18] = Rgba.Hex("#b8bec8");
        c[6, 13] = Rgba.Hex("#ff6a2a");
    }

    static readonly Rgba Fur = Rgba.Hex("#b08a5a");
    static readonly Rgba Belly = Rgba.Hex("#e8d4b0");
    static readonly Rgba Antler = Rgba.Hex("#ece0c4");
    static readonly Rgba Nose = Rgba.Hex("#e08a8a");

    static void JackalopeFront(Canvas c, bool back, bool hop)
    {
        var y = hop ? -2 : 0;
        if (hop)
        {
            c.Rect(5, 21, 2, 2, Fur.Shade(-0.2f));
            c.Rect(9, 21, 2, 2, Fur.Shade(-0.2f));
        }
        c.Ellipse(8, 18.5f + y, 5, 4, Fur);
        if (!back) c.Ellipse(8, 19.5f + y, 3, 2.5f, Belly);
        c.Ellipse(8, 13.5f + y, 3.5f, 3, Fur.Shade(back ? -0.1f : 0));
        // Ears out to the sides, antlers up and branching.
        c.Rect(3, 12 + y, 2, 1, Fur.Shade(-0.15f));
        c.Rect(11, 12 + y, 2, 1, Fur.Shade(-0.15f));
        c.Rect(6, 7 + y, 1, 4, Antler);
        c.Rect(9, 7 + y, 1, 4, Antler);
        c[5, 8 + y] = Antler; c[4, 7 + y] = Antler;
        c[10, 8 + y] = Antler; c[11, 7 + y] = Antler;
        c[7, 6 + y] = Antler; c[8, 6 + y] = Antler;
        if (back)
        {
            c.Ellipse(8, 21 + y, 1.6f, 1.4f, Rgba.Hex("#f4f0e8"));
            return;
        }
        c[6, 13 + y] = Palette.Eye;
        c[9, 13 + y] = Palette.Eye;
        c[7, 15 + y] = Nose;
        c[8, 15 + y] = Nose;
        if (!hop)
        {
            c.Rect(5, 22, 2, 1, Belly);
            c.Rect(9, 22, 2, 1, Belly);
        }
    }

    static void JackalopeSide(Canvas c, bool hop)
    {
        var y = hop ? -2 : 0;
        if (hop)
        {
            c.Rect(11, 20, 3, 1, Fur.Shade(-0.2f));
            c.Rect(13, 21, 2, 2, Fur.Shade(-0.2f));
            c.Rect(3, 20, 1, 2, Fur.Shade(-0.2f));
        }
        c.Ellipse(9.5f, 18.5f + y, 5, 3.6f, Fur);
        c.Ellipse(9, 20 + y, 3.5f, 1.6f, Belly);
        c.Ellipse(5, 14.5f + y, 3.2f, 2.8f, Fur);
        c.Rect(7, 12 + y, 4, 1, Fur.Shade(-0.15f)); // ear laid back
        c.Rect(5, 7 + y, 1, 5, Antler);
        c[4, 9 + y] = Antler; c[3, 8 + y] = Antler;
        c[6, 8 + y] = Antler; c[7, 7 + y] = Antler;
        c[4, 14 + y] = Palette.Eye;
        c[2, 15 + y] = Nose;
        c.Ellipse(14.5f, 17.5f + y, 1.5f, 1.4f, Rgba.Hex("#f4f0e8"));
        if (!hop)
        {
            c.Rect(11, 22, 4, 1, Belly);
            c.Rect(4, 22, 2, 1, Belly);
        }
    }
}

/// <summary>Props: sign, closed chest, open chest, campfire (16x16 each), then a 32x16 heap of boulders.</summary>
static class Props
{
    public static Canvas Sheet()
    {
        var sheet = new Canvas(16 * 6, 16);
        sheet.Stamp(Sign(), 0, 0);
        sheet.Stamp(Chest(open: false), 16, 0);
        sheet.Stamp(Chest(open: true), 32, 0);
        sheet.Stamp(Campfire(), 48, 0);
        sheet.Stamp(Boulders(), 64, 0);
        sheet.Outline(Palette.Outline, 16, 16);
        return sheet;
    }

    static Canvas Sign()
    {
        var c = new Canvas(16, 16);
        c.Rect(7, 9, 2, 7, Palette.Bark);
        var board = Rgba.Hex("#b8864a");
        c.Rect(2, 3, 12, 7, board);
        c.Rect(2, 3, 12, 1, board.Shade(0.2f));
        c.Rect(4, 5, 8, 1, board.Shade(-0.4f));
        c.Rect(4, 7, 6, 1, board.Shade(-0.4f));
        return c;
    }

    static Canvas Boulders()
    {
        var c = new Canvas(32, 16);
        var stone = Rgba.Hex("#8a8a8a");
        foreach (var (x, y, rx, ry, shade) in new[] { (8f, 11f, 7f, 5f, -0.1f), (23f, 11.5f, 8f, 4.5f, 0f), (15f, 7f, 6f, 5f, 0.1f), (27f, 6f, 3.5f, 3f, -0.05f) })
        {
            c.Ellipse(x, y, rx, ry, stone.Shade(shade));
            c.Ellipse(x - rx / 3, y - ry / 3, rx / 3, ry / 3, stone.Shade(shade + 0.25f));
        }
        return c;
    }

    static Canvas Campfire()
    {
        var c = new Canvas(16, 16);
        var stone = Rgba.Hex("#8a8a8a");
        foreach (var (x, y) in new[] { (2, 13), (5, 14), (9, 14), (12, 13), (3, 11), (12, 11) })
            c.Rect(x, y, 2, 2, stone.Shade(Palette.Noise(x, y, 4) * 0.3f - 0.15f));
        c.Rect(4, 12, 8, 2, Palette.Bark.Shade(-0.2f));
        c.Rect(5, 11, 6, 1, Palette.Bark);
        c.Ellipse(8, 8.5f, 3.5f, 4, Rgba.Hex("#e86a20"));
        c.Ellipse(8, 9.5f, 2.2f, 2.6f, Rgba.Hex("#f4b030"));
        c.Rect(7, 9, 2, 3, Rgba.Hex("#fff0a0"));
        c[8, 4] = Rgba.Hex("#e86a20");
        c[6, 5] = Rgba.Hex("#e86a20");
        return c;
    }

    static Canvas Chest(bool open)
    {
        var c = new Canvas(16, 16);
        var wood = Rgba.Hex("#9a5a2a");
        c.Rect(2, 8, 12, 7, wood);
        c.Rect(2, 11, 12, 1, Palette.Gold.Shade(-0.2f));
        if (open)
        {
            c.Rect(2, 3, 12, 4, wood.Shade(0.15f));
            c.Rect(3, 7, 10, 2, Rgba.Hex("#3a2010"));
            c[8, 7] = Palette.Gold;
        }
        else
        {
            c.Rect(2, 5, 12, 4, wood.Shade(0.15f));
            c.Rect(2, 8, 12, 1, wood.Shade(-0.3f));
            c.Rect(7, 8, 2, 3, Palette.Gold);
        }
        return c;
    }
}
