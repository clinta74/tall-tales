namespace TallTales.Core.Maps;

/// <summary>
/// Every tile a map can be painted with. The order is the tile's column in the tileset atlas, so
/// append new kinds at the end; inserting one shifts every tile after it.
/// </summary>
public enum TileKind
{
    Grass,
    Path,
    Flowers,
    Water,
    Bridge,
    Floor,
    Tree,
    Bush,
    Stump,
    Fence,
    Wall,
    Roof,
    Door,
    Rock,
    /// <summary>Railroad track on gravel, running north–south.</summary>
    Rail,
    /// <summary>Railroad track running east–west.</summary>
    RailSide,
    /// <summary>Bare stone underfoot, for tunnels and caves.</summary>
    Stone,
    /// <summary>A sheer rock face.</summary>
    Cliff,
    /// <summary>The dark mouth of a tunnel or cave, framed in timber: walkable, and dark inside.</summary>
    Mouth,
    /// <summary>Nothing: the black around an indoor room.</summary>
    Void,
    /// <summary>Furniture, standing on a floor.</summary>
    Bed,
    Shelf,
    Stove,
    Chair,
    /// <summary>Shallow, fast water you can wade, pushing whoever's in it one way.</summary>
    CurrentNorth,
    CurrentEast,
    CurrentSouth,
    CurrentWest,
    /// <summary>A boat's painted deck boards.</summary>
    Deck,
    /// <summary>Grey, sickly grass where Quill's grafting has spread.</summary>
    Blight,
    /// <summary>An apple tree, standing on the ground.</summary>
    AppleTree,
    /// <summary>An apple tree Quill has grafted: grey, bound up, every apple the same.</summary>
    BlightTree,
    /// <summary>Dry, cracked plains earth, blown bare.</summary>
    Dust,
    /// <summary>Standing wheat you can wade through.</summary>
    Wheat,
    /// <summary>Desert sand.</summary>
    Sand,
    /// <summary>A drop between the mesas: nobody walks it, but you can swing across on a rope.</summary>
    Chasm,
    /// <summary>The red rock of a mesa, piled up like a cliff.</summary>
    Mesa,
    /// <summary>A saguaro, standing on the sand.</summary>
    Cactus,
    /// <summary>Molten steel in a channel: nobody crosses it until Joe bends a bar over it.</summary>
    Molten,
    /// <summary>Riveted iron plate, a mill floor or a bar bent into a bridge.</summary>
    Iron,
    /// <summary>A cobbled street.</summary>
    Cobble,
    /// <summary>A marble floor, polished, in a hall of exhibits.</summary>
    Marble,
    /// <summary>A plastered wall over dark panelling, for grand rooms (the Hall).</summary>
    Plaster,
    /// <summary>A sooty brick wall, for mills and works.</summary>
    Brick,
    /// <summary>Indoors: a plank table; a length of shop counter (a row makes one long counter); a barrel; a fireplace in the back wall.</summary>
    Table,
    Counter,
    Barrel,
    Fireplace,
    /// <summary>A woven rug on the floor.</summary>
    Rug,
    /// <summary>Store shelving: jars, tins, sacks and cloth rather than books.</summary>
    StoreShelf,
    /// <summary>Snow, blue as it fell the winter Paul found Babe.</summary>
    Snow,
    /// <summary>A frozen pond (one of Paul's footprints, filled and frozen over): you can walk on it.</summary>
    Ice,
    /// <summary>A grassy hill or bank, piled up like a cliff: nobody climbs it, you go round.</summary>
    Hill,
    /// <summary>White chalk cliffs, by the sea.</summary>
    Chalk,
}

/// <summary>The solid part of a tile in tile pixels, from (Left, Top) up to but not including (Right, Bottom).</summary>
public readonly record struct TileBox(int Left, int Top, int Right, int Bottom);

public static class TileKinds
{
    public const int Size = 16;

    static readonly TileBox Full = new(0, 0, Size, Size);

    /// <summary>
    /// The part of the tile that blocks movement, or null if it doesn't. Things that stand up off
    /// the ground only block across their base, so a character can walk up behind a tree and be
    /// drawn behind its canopy.
    /// </summary>
    public static TileBox? Blocker(TileKind kind) => kind switch
    {
        TileKind.Water or TileKind.Wall or TileKind.Roof or TileKind.Door or TileKind.Cliff or TileKind.Void
            or TileKind.Chasm or TileKind.Mesa or TileKind.Molten or TileKind.Plaster or TileKind.Brick
            or TileKind.Hill or TileKind.Chalk => Full,
        TileKind.Cactus => new(4, 8, 12, 16),
        TileKind.Bed => new(1, 2, 15, 16),
        TileKind.Shelf => new(0, 6, 16, 16),
        TileKind.Stove => new(2, 6, 14, 16),
        TileKind.Chair => new(4, 9, 12, 16),
        TileKind.Table => new(1, 7, 15, 16),
        TileKind.Counter => new(0, 6, 16, 16),
        TileKind.Barrel => new(3, 8, 13, 16),
        TileKind.Fireplace => new(0, 4, 16, 16),
        TileKind.StoreShelf => new(0, 6, 16, 16),
        TileKind.Tree or TileKind.AppleTree or TileKind.BlightTree => new(2, 8, 14, 16),
        TileKind.Bush => new(1, 6, 15, 16),
        TileKind.Stump => new(3, 7, 13, 16),
        TileKind.Fence => new(0, 5, 16, 14),
        TileKind.Rock => new(2, 6, 14, 16),
        _ => null,
    };

    /// <summary>The way a current tile pushes whoever stands in it, as a step on the grid; null if it doesn't.</summary>
    public static (int X, int Y)? Current(TileKind kind) => kind switch
    {
        TileKind.CurrentNorth => (0, -1),
        TileKind.CurrentEast => (1, 0),
        TileKind.CurrentSouth => (0, 1),
        TileKind.CurrentWest => (-1, 0),
        _ => null,
    };

    /// <summary>Whether a character can stand on the tile.</summary>
    public static bool IsWalkable(TileKind kind) => Blocker(kind) is null;

    /// <summary>
    /// Whether the tile sits on the object layer, drawn over a ground tile and sorted by depth with
    /// the characters, rather than being the ground itself.
    /// </summary>
    public static bool IsObject(TileKind kind) => kind is TileKind.Tree or TileKind.AppleTree or TileKind.BlightTree or TileKind.Bush or TileKind.Stump
        or TileKind.Bed or TileKind.Shelf or TileKind.Stove or TileKind.Chair
        or TileKind.Table or TileKind.Counter or TileKind.Barrel or TileKind.Fireplace or TileKind.StoreShelf
        or TileKind.Fence or TileKind.Rock or TileKind.Cactus;
}
