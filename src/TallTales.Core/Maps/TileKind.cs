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
        TileKind.Water or TileKind.Wall or TileKind.Roof or TileKind.Door or TileKind.Cliff or TileKind.Void => Full,
        TileKind.Bed => new(1, 2, 15, 16),
        TileKind.Shelf => new(0, 6, 16, 16),
        TileKind.Stove => new(2, 6, 14, 16),
        TileKind.Chair => new(4, 9, 12, 16),
        TileKind.Tree => new(2, 8, 14, 16),
        TileKind.Bush => new(1, 6, 15, 16),
        TileKind.Stump => new(3, 7, 13, 16),
        TileKind.Fence => new(0, 5, 16, 14),
        TileKind.Rock => new(2, 6, 14, 16),
        _ => null,
    };

    /// <summary>Whether a character can stand on the tile.</summary>
    public static bool IsWalkable(TileKind kind) => Blocker(kind) is null;

    /// <summary>
    /// Whether the tile sits on the object layer, drawn over a ground tile and sorted by depth with
    /// the characters, rather than being the ground itself.
    /// </summary>
    public static bool IsObject(TileKind kind) => kind is TileKind.Tree or TileKind.Bush or TileKind.Stump
        or TileKind.Bed or TileKind.Shelf or TileKind.Stove or TileKind.Chair
        or TileKind.Fence or TileKind.Rock;
}
