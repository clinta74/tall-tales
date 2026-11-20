using System.Numerics;

namespace TallTales.Core.Movement;

/// <summary>
/// Driving an animal somewhere by walking up behind it (Babe in the blue snow): it shies away from
/// whoever comes close, quicker the closer they are, and otherwise stands and sulks. Steer it by
/// where you come at it from.
/// </summary>
public static class Herding
{
    /// <summary>How close someone gets, in pixels, before it moves off.</summary>
    public const float ShyRadius = 64;

    /// <summary>How fast it goes when someone's right on top of it, in pixels a second.</summary>
    public const float Speed = 80;

    /// <summary>How fast it goes as someone just comes within <see cref="ShyRadius"/>, as a share of <see cref="Speed"/>.</summary>
    public const float EdgeShare = 0.35f;

    /// <summary>Which way and how fast it moves, away from <paramref name="herder"/>; zero once they're far enough off.</summary>
    public static Vector2 Step(Vector2 self, Vector2 herder)
    {
        var away = self - herder;
        var distance = away.Length();
        if (distance >= ShyRadius) return Vector2.Zero;
        if (distance < 0.01f) return new Vector2(0, Speed);
        var closeness = 1 - distance / ShyRadius;
        return away / distance * Speed * (EdgeShare + (1 - EdgeShare) * closeness);
    }

    /// <summary>Whether it's got where it was being driven.</summary>
    public static bool Arrived(Vector2 self, Vector2 goal, float radius) => Vector2.Distance(self, goal) <= radius;
}
