namespace TallTales.Core.Story;

/// <summary>A church steeple standing up into the sky, in one lane at a distance along the way.</summary>
public readonly record struct Steeple(float At, int Lane);

/// <summary>How a flight ended.</summary>
public enum FlightEnd
{
    /// <summary>Still flying.</summary>
    None,
    /// <summary>Came down at the far end before the sun was up.</summary>
    Arrived,
    /// <summary>Touched a steeple: the bargain's broken, and down they go.</summary>
    Steeple,
    /// <summary>The sun came up first, and a flying canoe can't fly by day.</summary>
    Dawn,
}

/// <summary>
/// La Chasse-galerie: the flying canoe, carried over the country in the night on a bargain. The
/// bargain is the rule: don't touch a church steeple, and be down before the sun's up. The canoe
/// flies in one of three lanes and the player steers between them round the steeples; paddling
/// speeds it up, and the speed dies back to a glide when they stop. Gliding alone won't get there
/// before dawn.
/// </summary>
public sealed class CanoeFlight
{
    public const int Lanes = 3;
    public const float GlideSpeed = 70;
    public const float MaxSpeed = 240;
    public const float PaddleBoost = 30;
    /// <summary>How fast speed dies back to a glide, per second.</summary>
    public const float Drag = 55;
    /// <summary>How far either side of a steeple the canoe touches it.</summary>
    public const float SteepleReach = 12;

    readonly List<Steeple> steeples = new();

    /// <param name="length">How far there is to fly.</param>
    /// <param name="dawn">Seconds until the sun is up.</param>
    public CanoeFlight(float length, float dawn, int seed)
    {
        Length = length;
        Dawn = dawn;
        var random = new Random(seed);
        // A steeple every so often, sometimes two side by side, never all three lanes at once.
        for (var at = 300f; at < length - 150; at += 130 + random.Next(0, 110))
        {
            var lane = random.Next(Lanes);
            steeples.Add(new Steeple(at, lane));
            if (random.Next(3) == 0) steeples.Add(new Steeple(at, (lane + 1 + random.Next(Lanes - 1)) % Lanes));
        }
    }

    public float Length { get; }
    public float Dawn { get; }
    public IReadOnlyList<Steeple> Steeples => steeples;

    public float Distance { get; private set; }
    public float Speed { get; private set; } = GlideSpeed;
    public int Lane { get; private set; } = 1;
    /// <summary>Seconds flown so far.</summary>
    public float Clock { get; private set; }
    public FlightEnd End { get; private set; }
    public bool IsOver => End != FlightEnd.None;
    public bool Won => End == FlightEnd.Arrived;

    /// <summary>How far through the night it is, 0 to 1.</summary>
    public float Night => Math.Min(1, Clock / Dawn);

    /// <summary>One stroke of the paddle.</summary>
    public void Paddle()
    {
        if (IsOver) return;
        Speed = Math.Min(MaxSpeed, Speed + PaddleBoost);
    }

    /// <summary>Moves a lane left (-1) or right (+1).</summary>
    public void Steer(int direction)
    {
        if (IsOver) return;
        Lane = Math.Clamp(Lane + Math.Sign(direction), 0, Lanes - 1);
    }

    public void Tick(float delta)
    {
        if (IsOver) return;
        Clock += delta;
        Speed = Speed > GlideSpeed ? Math.Max(GlideSpeed, Speed - Drag * delta) : GlideSpeed;
        var before = Distance;
        Distance = Math.Min(Length, Distance + Speed * delta);
        if (steeples.Any(s => s.Lane == Lane && s.At + SteepleReach >= before && s.At - SteepleReach <= Distance))
            End = FlightEnd.Steeple;
        else if (Distance >= Length) End = FlightEnd.Arrived;
        else if (Clock >= Dawn) End = FlightEnd.Dawn;
    }
}
