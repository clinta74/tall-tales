namespace TallTales.Core.Maps;

/// <summary>
/// A building written into a map as a block of roof rows over wall rows, with doors in the bottom
/// row: <c>RRRRRR / WWWWWW / WWDWWW</c>. The art draws each distinct shape as one picture.
/// </summary>
/// <param name="At">The top-left cell.</param>
/// <param name="RoofRows">How many of the top rows are roof.</param>
/// <param name="Doors">Columns, from the left, with a door in the bottom row.</param>
/// <param name="Style">How it's built (see <see cref="MapLayout.BuildingStyle"/>): a log cabin unless the map says otherwise.</param>
public sealed record Building(GridPoint At, int Width, int Height, int RoofRows, IReadOnlyList<int> Doors, string Style = "cabin")
{
    /// <summary>The doors (columns, as in <see cref="Doors"/>) that lead inside: drawn standing ajar, the rest shut.</summary>
    public IReadOnlyList<int> OpenDoors { get; init; } = [];

    /// <summary>
    /// The name of the picture for this shape; the art tool renders one per name it finds in the
    /// maps. A door that leads inside is marked with an "o" (<c>cabin_8x4_r2_d3o</c>).
    /// </summary>
    public string ArtName => $"{Style}_{Width}x{Height}_r{RoofRows}_d{string.Join("-", Doors.Select(d => OpenDoors.Contains(d) ? $"{d}o" : $"{d}"))}";

    public bool Contains(GridPoint p) => p.X >= At.X && p.X < At.X + Width && p.Y >= At.Y && p.Y < At.Y + Height;
}

public static class Buildings
{
    /// <summary>Whether a door leads inside: an exit on it, or on the doorstep just below it.</summary>
    public static bool LeadsInside(MapLayout map, GridPoint door) =>
        map.Exits.Any(e => e.Contains(door) || e.Contains(new GridPoint(door.X, door.Y + 1)));

    static bool IsPart(TileKind kind) => kind is TileKind.Roof or TileKind.Wall or TileKind.Door;

    /// <summary>
    /// Every tidy building on the map: a solid rectangle of roof rows, then wall rows with doors
    /// only in the bottom one. Blocks of building tiles that don't fit that shape are left out (they
    /// stay drawn tile by tile).
    /// </summary>
    public static IReadOnlyList<Building> Find(MapLayout map)
    {
        var seen = new bool[map.Width, map.Height];
        var found = new List<Building>();
        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                if (seen[x, y] || !IsPart(map.CellAt(new(x, y)).Ground)) continue;
                var cells = Flood(map, new GridPoint(x, y), seen);
                if (Shape(map, cells) is { } building) found.Add(building);
            }
        return found;
    }

    static List<GridPoint> Flood(MapLayout map, GridPoint start, bool[,] seen)
    {
        var cells = new List<GridPoint>();
        var queue = new Queue<GridPoint>([start]);
        seen[start.X, start.Y] = true;
        while (queue.TryDequeue(out var p))
        {
            cells.Add(p);
            foreach (var n in new GridPoint[] { new(p.X + 1, p.Y), new(p.X - 1, p.Y), new(p.X, p.Y + 1), new(p.X, p.Y - 1) })
            {
                if (!map.InBounds(n) || seen[n.X, n.Y] || !IsPart(map.CellAt(n).Ground)) continue;
                seen[n.X, n.Y] = true;
                queue.Enqueue(n);
            }
        }
        return cells;
    }

    static Building? Shape(MapLayout map, List<GridPoint> cells)
    {
        int left = cells.Min(c => c.X), top = cells.Min(c => c.Y);
        int width = cells.Max(c => c.X) - left + 1, height = cells.Max(c => c.Y) - top + 1;
        if (cells.Count != width * height) return null;

        TileKind Row(int row) => map.CellAt(new(left, top + row)).Ground;
        var roofRows = 0;
        while (roofRows < height && Row(roofRows) == TileKind.Roof) roofRows++;
        if (roofRows == 0 || roofRows == height) return null;

        var doors = new List<int>();
        for (var row = 0; row < height; row++)
            for (var col = 0; col < width; col++)
            {
                var kind = map.CellAt(new(left + col, top + row)).Ground;
                var expected = row < roofRows ? kind == TileKind.Roof
                    : row == height - 1 ? kind is TileKind.Wall or TileKind.Door
                    : kind == TileKind.Wall;
                if (!expected) return null;
                if (kind == TileKind.Door) doors.Add(col);
            }
        return new Building(new GridPoint(left, top), width, height, roofRows, doors, map.BuildingStyle)
        {
            OpenDoors = doors.Where(d => LeadsInside(map, new GridPoint(left + d, top + height - 1))).ToList(),
        };
    }
}
