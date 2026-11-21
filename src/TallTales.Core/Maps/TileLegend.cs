namespace TallTales.Core.Maps;

/// <summary>
/// The characters a map's rows are written in. An object tile (a tree, a fence) stands on grass
/// unless the legend says otherwise, so a map never has to spell out what is underneath.
/// </summary>
public static class TileLegend
{
    public readonly record struct Cell(TileKind Ground, TileKind? Object)
    {
        public bool IsWalkable => Object is null && TileKinds.IsWalkable(Ground);
    }

    static readonly Dictionary<char, Cell> Cells = new()
    {
        ['.'] = new(TileKind.Grass, null),
        [','] = new(TileKind.Path, null),
        ['*'] = new(TileKind.Flowers, null),
        ['~'] = new(TileKind.Water, null),
        ['='] = new(TileKind.Bridge, null),
        ['_'] = new(TileKind.Floor, null),
        ['W'] = new(TileKind.Wall, null),
        ['R'] = new(TileKind.Roof, null),
        ['D'] = new(TileKind.Door, null),
        ['T'] = new(TileKind.Grass, TileKind.Tree),
        ['b'] = new(TileKind.Grass, TileKind.Bush),
        ['s'] = new(TileKind.Grass, TileKind.Stump),
        ['#'] = new(TileKind.Grass, TileKind.Fence),
        ['o'] = new(TileKind.Grass, TileKind.Rock),
        ['|'] = new(TileKind.Path, TileKind.Fence),
        ['+'] = new(TileKind.Rail, null),
        ['-'] = new(TileKind.RailSide, null),
        [':'] = new(TileKind.Stone, null),
        ['^'] = new(TileKind.Cliff, null),
        ['O'] = new(TileKind.Stone, TileKind.Rock),
        ['%'] = new(TileKind.Mouth, null),
        ['X'] = new(TileKind.Void, null),
        ['B'] = new(TileKind.Floor, TileKind.Bed),
        ['h'] = new(TileKind.Floor, TileKind.Shelf),
        ['S'] = new(TileKind.Floor, TileKind.Stove),
        ['c'] = new(TileKind.Floor, TileKind.Chair),
        ['A'] = new(TileKind.CurrentNorth, null),
        ['>'] = new(TileKind.CurrentEast, null),
        ['v'] = new(TileKind.CurrentSouth, null),
        ['<'] = new(TileKind.CurrentWest, null),
        ['d'] = new(TileKind.Deck, null),
        ['x'] = new(TileKind.Blight, null),
        ['Y'] = new(TileKind.Blight, TileKind.Tree),
        ['a'] = new(TileKind.Grass, TileKind.AppleTree),
        ['y'] = new(TileKind.Blight, TileKind.BlightTree),
        ['u'] = new(TileKind.Dust, null),
        ['w'] = new(TileKind.Wheat, null),
        ['n'] = new(TileKind.Sand, null),
        ['V'] = new(TileKind.Chasm, null),
        ['M'] = new(TileKind.Mesa, null),
        ['k'] = new(TileKind.Sand, TileKind.Cactus),
        ['q'] = new(TileKind.Sand, TileKind.Rock),
        ['f'] = new(TileKind.Dust, TileKind.Fence),
        ['g'] = new(TileKind.Sand, TileKind.Fence),
        ['m'] = new(TileKind.Molten, null),
        ['i'] = new(TileKind.Iron, null),
        ['z'] = new(TileKind.Cobble, null),
        ['j'] = new(TileKind.Marble, null),
        ['l'] = new(TileKind.Cobble, TileKind.Fence),
        ['r'] = new(TileKind.Cobble, TileKind.Rock),
        ['P'] = new(TileKind.Plaster, null),
        ['K'] = new(TileKind.Brick, null),
        ['t'] = new(TileKind.Floor, TileKind.Table),
        ['C'] = new(TileKind.Floor, TileKind.Counter),
        ['e'] = new(TileKind.Floor, TileKind.Barrel),
        ['F'] = new(TileKind.Floor, TileKind.Fireplace),
        ['U'] = new(TileKind.Rug, null),
        ['G'] = new(TileKind.Floor, TileKind.StoreShelf),
        ['N'] = new(TileKind.Snow, null),
        ['I'] = new(TileKind.Ice, null),
        ['E'] = new(TileKind.Snow, TileKind.Tree),
        ['L'] = new(TileKind.Snow, TileKind.Bush),
        ['Q'] = new(TileKind.Snow, TileKind.Rock),
        ['Z'] = new(TileKind.Snow, TileKind.Stump),
        ['H'] = new(TileKind.Hill, null),
        ['J'] = new(TileKind.Chalk, null),
    };

    public static bool TryGet(char symbol, out Cell cell) => Cells.TryGetValue(symbol, out cell);

    public static IEnumerable<char> Symbols => Cells.Keys;
}
