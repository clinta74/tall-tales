using System.Numerics;

namespace TallTales.Core.Story;

/// <summary>
/// Greasing Paul's griddle for breakfast: it's so big the cooks skate on it with sides of bacon
/// strapped to their boots. The skater slides about on the grease (pushing changes their speed,
/// not straight where they are), and greases every cell they pass over. A few seconds in, the
/// batter starts pouring from the far end and comes down the griddle a row at a time: every cell
/// it lands on that was greased makes a flapjack, every one that wasn't sticks. Few enough stuck,
/// and breakfast is saved.
/// </summary>
public sealed class GriddleRun
{
    /// <summary>The griddle's size, in cells.</summary>
    public const int Columns = 14, Rows = 8;

    /// <summary>How hard a push speeds the skater up, in cells a second per second.</summary>
    public const float Push = 10;

    /// <summary>How quickly the skater slows with nobody pushing, as a share of their speed a second.</summary>
    public const float Glide = 0.9f;

    public const float MaxSpeed = 7.5f;

    /// <summary>How far round the skater the bacon greases, in cells.</summary>
    public const float Reach = 0.75f;

    /// <summary>The batter waits this long before it starts coming, in seconds.</summary>
    public const float PourStart = 5;

    /// <summary>How fast the batter comes down the griddle, in rows a second.</summary>
    public const float PourSpeed = 0.32f;

    /// <summary>The share of the cells that can stick and still have breakfast count.</summary>
    public const float Forgiven = 0.15f;

    readonly bool[,] greased = new bool[Columns, Rows];
    int poured;

    public GriddleRun()
    {
        Position = new Vector2(Columns / 2f, Rows - 1);
        Grease();
    }

    /// <summary>Where the skater is, in cells from the griddle's top left corner.</summary>
    public Vector2 Position { get; private set; }

    public Vector2 Velocity { get; private set; }

    public float Clock { get; private set; }

    /// <summary>Flapjacks made, and cells the batter stuck to.</summary>
    public int Flapjacks { get; private set; }
    public int Stuck { get; private set; }

    /// <summary>How far down the griddle the batter has come, in rows (0 until it starts).</summary>
    public float Batter => Math.Clamp((Clock - PourStart) * PourSpeed, 0, Rows);

    public bool IsGreased(int column, int row) => greased[column, row];

    /// <summary>Whether the batter has reached a row.</summary>
    public bool IsPoured(int row) => row < poured;

    public bool IsOver => poured >= Rows;

    public bool Won => IsOver && Stuck <= (int)(Columns * Rows * Forgiven);

    /// <summary>The share of the griddle greased so far.</summary>
    public float Greased
    {
        get
        {
            var n = 0;
            foreach (var g in greased) if (g) n++;
            return n / (float)(Columns * Rows);
        }
    }

    /// <param name="push">The way the player pushes, each part from -1 to 1.</param>
    public void Tick(float delta, Vector2 push)
    {
        if (IsOver) return;
        Clock += delta;
        if (push.LengthSquared() > 1) push = Vector2.Normalize(push);
        var velocity = Velocity + push * Push * delta;
        velocity *= MathF.Max(0, 1 - Glide * delta);
        if (velocity.Length() > MaxSpeed) velocity = Vector2.Normalize(velocity) * MaxSpeed;
        var at = Position + velocity * delta;
        // The griddle's rim bounces the skater back, losing some speed.
        if (at.X < 0 || at.X > Columns) { velocity.X = -velocity.X * 0.5f; at.X = Math.Clamp(at.X, 0, Columns); }
        if (at.Y < 0 || at.Y > Rows) { velocity.Y = -velocity.Y * 0.5f; at.Y = Math.Clamp(at.Y, 0, Rows); }
        Position = at;
        Velocity = velocity;
        Grease();
        while (poured < Rows && Batter >= poured + 1)
        {
            for (var c = 0; c < Columns; c++)
                if (greased[c, poured]) Flapjacks++;
                else Stuck++;
            poured++;
        }
    }

    void Grease()
    {
        for (var c = 0; c < Columns; c++)
            for (var r = 0; r < Rows; r++)
                if (Vector2.Distance(Position, new Vector2(c + 0.5f, r + 0.5f)) <= Reach + 0.5f) greased[c, r] = true;
    }

    /// <summary>
    /// A push that skates back and forth across the griddle a row at a time from the far end,
    /// ahead of the batter (for scripted test runs, and to show it can be done).
    /// </summary>
    public Vector2 AutoPush()
    {
        // The first row (from the top) that still has an ungreased cell.
        for (var r = 0; r < Rows; r++)
        {
            var left = Enumerable.Range(0, Columns).Where(c => !greased[c, r]).ToList();
            if (left.Count == 0) continue;
            var target = left.MinBy(c => MathF.Abs(c + 0.5f - Position.X));
            var want = new Vector2(target + 0.5f, r + 0.5f) - Position;
            // Aim where it needs to go, braking against the speed it already has.
            var steer = want * 3 - Velocity;
            return steer.LengthSquared() > 1 ? Vector2.Normalize(steer) : steer;
        }
        return -Velocity;
    }
}
