namespace TallTales.Core.Story;

/// <summary>How the shaker's turn of the steel went for one blow of the hammer.</summary>
public enum SteelTurn { None, Good, Fair, Missed }

/// <summary>
/// Shaking for John Henry: he swings, and between blows the shaker turns the steel so it bites
/// fresh rock. Each blow lands on a beat; press as it lands. A good turn drives the steel half a
/// foot, a fair one less; a missed one binds it, and John stops a beat while you set it right.
/// Practice ends once the steel's driven deep enough. The race runs a set number of blows, the
/// beat quickening, against the steam drill grinding steadily on beside you: win by being deeper.
/// </summary>
public sealed class SteelDrive
{
    /// <summary>How close to the blow a press counts as good, or fair, in seconds either way.</summary>
    public const float GoodWindow = 0.1f, FairWindow = 0.2f;

    /// <summary>How far a good and a fair turn drive the steel, in feet.</summary>
    public const float GoodDepth = 0.5f, FairDepth = 0.25f;

    /// <summary>The first beat (seconds between blows), and how quick the race's gets.</summary>
    public const float FirstBeat = 1.0f, QuickestBeat = 0.62f;

    /// <summary>How much quicker the race's beat gets each blow.</summary>
    public const float Quickens = 0.985f;

    /// <summary>How deep practice has to go, in feet.</summary>
    public const float PracticeDepth = 4;

    /// <summary>How many blows the race lasts.</summary>
    public const int RaceBlows = 30;

    /// <summary>How fast the steam drill bores, in feet a second.</summary>
    public const float DrillRate = 0.4f;

    /// <summary>Seconds before the first blow.</summary>
    public const float Lead = 1.5f;

    bool pressed;
    SteelTurn turn;

    public SteelDrive(bool race)
    {
        IsRace = race;
        NextBlow = Lead;
    }

    public bool IsRace { get; }

    public float Clock { get; private set; }

    /// <summary>When the next blow lands.</summary>
    public float NextBlow { get; private set; }

    /// <summary>Seconds between blows just now.</summary>
    public float Beat { get; private set; } = FirstBeat;

    /// <summary>How deep John's steel is, and the drill's, in feet.</summary>
    public float Depth { get; private set; }
    public float DrillDepth { get; private set; }

    /// <summary>Blows swung so far (a bound steel's lost beat isn't one, but the drill keeps boring through it).</summary>
    public int Blows { get; private set; }

    public int Good { get; private set; }
    public int Fair { get; private set; }
    public int Missed { get; private set; }

    /// <summary>How the last blow went, for the screen to show; and when it landed.</summary>
    public SteelTurn Last { get; private set; }
    public float LastAt { get; private set; } = float.NegativeInfinity;

    /// <summary>The steel's bound and John's waiting while it's set right.</summary>
    public bool Bound { get; private set; }

    /// <summary>How far through the beat the next blow is, 0 just after the last to 1 as it lands (for the closing ring).</summary>
    public float Approach => Math.Clamp(1 - (NextBlow - Clock) / Beat, 0, 1);

    public bool IsOver => IsRace ? Blows >= RaceBlows : Depth >= PracticeDepth;

    public bool Won => IsOver && (!IsRace || Depth > DrillDepth);

    /// <summary>The shaker turns the steel. One turn a blow; pressing again does nothing.</summary>
    public void Press()
    {
        if (IsOver || pressed || Bound) return;
        var off = MathF.Abs(Clock - NextBlow);
        // Too early for this blow altogether: it's a fumble, and the steel binds.
        if (off > FairWindow && Clock < NextBlow && NextBlow - Clock > Beat * 0.5f) return;
        pressed = true;
        turn = off <= GoodWindow ? SteelTurn.Good : off <= FairWindow ? SteelTurn.Fair : SteelTurn.Missed;
    }

    public void Tick(float delta)
    {
        if (IsOver) return;
        Clock += delta;
        if (Bound && Clock >= BoundUntil) Bound = false;
        if (IsRace) DrillDepth += DrillRate * delta;
        // The blow's window has closed: it lands as the turn went.
        if (Clock < NextBlow + FairWindow) return;
        var result = pressed ? turn : SteelTurn.Missed;
        Last = result;
        LastAt = NextBlow;
        Blows++;
        switch (result)
        {
            case SteelTurn.Good:
                Good++;
                Depth += GoodDepth;
                break;
            case SteelTurn.Fair:
                Fair++;
                Depth += FairDepth;
                break;
            default:
                Missed++;
                break;
        }
        pressed = false;
        turn = SteelTurn.None;
        if (IsRace) Beat = MathF.Max(QuickestBeat, Beat * Quickens);
        // A bound steel costs a beat while it's set right.
        Bound = result == SteelTurn.Missed;
        NextBlow += Beat * (Bound ? 2 : 1);
        if (Bound) BoundUntil = NextBlow - Beat;
    }

    /// <summary>When a bound steel's set right again.</summary>
    public float BoundUntil { get; private set; }

    /// <summary>For scripted runs: whether a shaker with a perfect eye would press now.</summary>
    public bool AutoPress() => !pressed && !Bound && MathF.Abs(Clock - NextBlow) <= 0.02f;
}
