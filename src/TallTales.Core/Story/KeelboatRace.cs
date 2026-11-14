namespace TallTales.Core.Story;

/// <summary>A snag in the river: a sunk log or a rock, in one lane at a distance down the course.</summary>
public readonly record struct Snag(float At, int Lane);

/// <summary>
/// A keelboat race down a river of three lanes. The player poles for speed (each push adds some,
/// and it drains away when they stop) and steers between lanes to miss snags; hitting one stops
/// the boat dead for a moment. The rival keeps a steady pace, pressing harder when behind and
/// easing off when well ahead, so the race stays close. First to the end of the course wins.
/// </summary>
public sealed class KeelboatRace
{
    public const int Lanes = 3;
    public const float CruiseSpeed = 50;
    public const float MaxSpeed = 250;
    public const float PoleBoost = 32;
    /// <summary>How fast speed drains towards cruising, per second.</summary>
    public const float Drag = 60;
    public const float RivalSpeed = 175;
    /// <summary>How long a snag holds the boat.</summary>
    public const float StuckTime = 0.8f;
    /// <summary>How far either side of a snag the boat touches it.</summary>
    public const float SnagReach = 14;

    readonly List<Snag> snags;
    readonly HashSet<int> hit = new();

    public KeelboatRace(float length, int seed)
    {
        Length = length;
        var random = new Random(seed);
        snags = new List<Snag>();
        // A snag every so often, never in every lane at once, none at the start line.
        for (var at = 260f; at < length - 120; at += 110 + random.Next(0, 90))
            snags.Add(new Snag(at, random.Next(Lanes)));
    }

    public float Length { get; }
    public IReadOnlyList<Snag> Snags => snags;

    public float Distance { get; private set; }
    public float Speed { get; private set; } = CruiseSpeed;
    public int Lane { get; private set; } = 1;
    public float RivalDistance { get; private set; }
    public float Stuck { get; private set; }
    public int SnagsHit => hit.Count;

    public bool IsOver { get; private set; }

    /// <summary>Whether the player got there first (only meaningful once it's over). A dead heat goes to the player.</summary>
    public bool Won { get; private set; }

    /// <summary>One push on the pole.</summary>
    public void Pole()
    {
        if (IsOver || Stuck > 0) return;
        Speed = Math.Min(MaxSpeed, Speed + PoleBoost);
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
        var gap = Distance - RivalDistance;
        var rival = RivalSpeed * (gap > 0 ? 1 + Math.Min(0.25f, gap / 800) : 1 - Math.Min(0.3f, -gap / 600));
        RivalDistance = Math.Min(Length, RivalDistance + rival * delta);
        Move(delta);
        if (Distance >= Length) (IsOver, Won) = (true, true);
        else if (RivalDistance >= Length) (IsOver, Won) = (true, false);
    }

    void Move(float delta)
    {
        if (Stuck > 0)
        {
            Stuck = Math.Max(0, Stuck - delta);
            return;
        }
        Speed = Speed > CruiseSpeed ? Math.Max(CruiseSpeed, Speed - Drag * delta) : CruiseSpeed;
        var before = Distance;
        Distance = Math.Min(Length, Distance + Speed * delta);
        for (var i = 0; i < snags.Count; i++)
        {
            var snag = snags[i];
            if (snag.Lane != Lane || hit.Contains(i) || snag.At + SnagReach < before || snag.At - SnagReach > Distance) continue;
            hit.Add(i);
            Distance = Math.Max(before, snag.At - SnagReach);
            Speed = CruiseSpeed;
            Stuck = StuckTime;
            break;
        }
    }
}
