namespace TallTales.Game;

/// <summary>Collision layer bits, matching the names under Project Settings → Layer Names → 2D Physics.</summary>
public static class PhysicsLayers
{
    /// <summary>Solid tiles and the map's outer edge.</summary>
    public const uint World = 1 << 0;

    /// <summary>Party members. They don't collide with each other, or with enemies.</summary>
    public const uint Party = 1 << 1;

    /// <summary>NPCs, signs, chests: solid, and what the interact probe looks for.</summary>
    public const uint Props = 1 << 2;

    /// <summary>Enemy bodies. They bump into each other but pass through the party.</summary>
    public const uint Enemies = 1 << 3;

    /// <summary>Where party members can be hit; enemy attacks look for it.</summary>
    public const uint PartyHurt = 1 << 4;

    /// <summary>Where enemies can be hit; party attacks look for it.</summary>
    public const uint EnemyHurt = 1 << 5;
}
