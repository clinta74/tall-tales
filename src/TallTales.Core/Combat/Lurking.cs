using System.Numerics;

namespace TallTales.Core.Combat;

/// <summary>What a lurker does this tick (see <see cref="Lurker"/>).</summary>
/// <param name="Hidden">Hidden from the one you're steering: it can't be seen or hit.</param>
/// <param name="Slip">Caught in front of them while hidden: it slips round behind them at once.</param>
/// <param name="Spot">The spot right behind the one you're steering, where it wants to be.</param>
public readonly record struct LurkStep(bool Hidden, bool Slip, Vector2 Spot);

/// <summary>
/// The Hidebehind's rules. It stalks whoever you're steering and stays at their back, where they
/// can't see it: hidden like that, it can't be hit. Turn to face it and it slips round behind
/// you again. Switch who you steer, though, and it's caught in the open for a moment while it
/// works round to the new one's back, and everyone can see it, and hit it.
/// </summary>
public sealed class Lurker
{
    /// <summary>How far behind the one you're steering it likes to be.</summary>
    public const float Distance = 30;

    /// <summary>How long it's caught in the open after you switch.</summary>
    public const float ExposedTime = 2.6f;

    /// <summary>Further away than this it's just a shape in the dark, and it doesn't bother slipping.</summary>
    public const float SlipRange = 120;

    string? leader;

    /// <summary>Seconds left caught in the open.</summary>
    public float Exposed { get; private set; }

    public bool IsHidden => Exposed <= 0;

    /// <summary>Whether something at <paramref name="it"/> is at the back of someone at <paramref name="member"/> looking along <paramref name="facing"/>.</summary>
    public static bool IsBehind(Vector2 member, Vector2 facing, Vector2 it) =>
        facing != Vector2.Zero && Vector2.Dot(facing, it - member) < 0;

    /// <summary>The spot right at the back of someone looking along <paramref name="facing"/>.</summary>
    public static Vector2 SpotBehind(Vector2 member, Vector2 facing) =>
        facing == Vector2.Zero ? member + new Vector2(0, -Distance) : member - Vector2.Normalize(facing) * Distance;

    /// <param name="leaderId">Who you're steering now; a change catches it in the open.</param>
    public LurkStep Tick(string leaderId, Vector2 leaderAt, Vector2 leaderFacing, Vector2 self, float delta)
    {
        if (leader is not null && leader != leaderId) Exposed = ExposedTime;
        leader = leaderId;
        Exposed = MathF.Max(0, Exposed - delta);
        var spot = SpotBehind(leaderAt, leaderFacing);
        var slip = IsHidden && !IsBehind(leaderAt, leaderFacing, self) && Vector2.Distance(leaderAt, self) <= SlipRange;
        return new LurkStep(IsHidden, slip, spot);
    }
}
