using Godot;

namespace TallTales.Game;

/// <summary>
/// Freezes the action for a few hundredths of a second when a hit lands, so hits feel solid.
/// Overlapping freezes don't stack; the freeze lasts until the latest one ends.
/// </summary>
public static class HitStop
{
    const double Slow = 0.05;

    static ulong until;

    /// <summary>Counts freezes, so only the timer of the latest one puts the speed back.</summary>
    static int latest;

    public static void Freeze(Node any, double seconds)
    {
        var end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
        if (end <= until) return;
        until = end;
        var mine = ++latest;
        Engine.TimeScale = Slow;
        var timer = any.GetTree().CreateTimer(seconds, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
        timer.Timeout += () =>
        {
            if (mine == latest) Clear();
        };
    }

    /// <summary>Back to normal speed at once, e.g. when the game is reset.</summary>
    public static void Clear()
    {
        until = 0;
        Engine.TimeScale = 1;
    }
}
