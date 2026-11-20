using Godot;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>
/// Makes an animal on the map one that can be driven (Babe in the blue snow): it shies away from
/// whoever's leading the party (see <see cref="Herding"/>), sliding along anything in its way
/// rather than stopping dead, and reports once it's where it was being driven.
/// </summary>
public partial class HerdMover : Node
{
    public HerdDef Herd { get; init; } = null!;

    /// <summary>Who it shies from: the leader's feet, or null for nobody (between maps, say).</summary>
    public Func<Vector2?> Herder { get; set; } = () => null;

    public event Action<HerdDef>? Arrived;

    /// <summary>
    /// For scripted runs: it's driven as if someone walked just behind it along the map's path to
    /// where it's going, without moving the party (which checks the way is wide enough for it).
    /// </summary>
    public static bool Autopilot { get; set; }

    double logged;

    Npc npc = null!;
    FieldMap? map;
    bool done;

    public override void _Ready()
    {
        npc = GetParent<Npc>();
        map = npc.GetParent()?.GetParent() as FieldMap;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (done || map is null) return;
        var goal = FieldMap.StandingSpot(Herd.To);
        if (Autopilot && !Controls.IsLocked)
        {
            var path = map.Path(npc.GlobalPosition, goal);
            var next = path.FirstOrDefault(p => p.DistanceTo(npc.GlobalPosition) > 6, goal);
            var behind = npc.GlobalPosition - (next - npc.GlobalPosition).Normalized() * 24;
            Herder = () => behind;
            if ((logged -= delta) <= 0)
            {
                logged = 2;
                DevTools.Log($"herd: {npc.Data.Id} at {npc.GlobalPosition.Round()}, {npc.GlobalPosition.DistanceTo(goal):0} px to go");
            }
        }
        if (Controls.IsLocked || Herder() is not { } herder)
        {
            npc.Stride(Vector2.Zero);
            return;
        }
        var step = Herding.Step(ToCore(npc.GlobalPosition), ToCore(herder));
        var velocity = new Vector2(step.X, step.Y);
        var moved = Vector2.Zero;
        if (velocity != Vector2.Zero)
        {
            var move = velocity * (float)delta;
            // Straight on if it can; otherwise along whichever way isn't blocked, so it slides
            // down a fence or a treeline instead of sticking to it.
            Vector2[] tries = [move, move.Rotated(0.6f), move.Rotated(-0.6f), new(move.X, 0), new(0, move.Y),
                move.Orthogonal() * 0.6f, -move.Orthogonal() * 0.6f];
            foreach (var t in tries)
            {
                if (t.LengthSquared() < 0.0001f || !Fits(npc.GlobalPosition + t)) continue;
                npc.GlobalPosition += t;
                moved = t;
                break;
            }
        }
        npc.Stride(moved / (float)delta);

        if (Herding.Arrived(ToCore(npc.GlobalPosition), ToCore(goal), Herd.Radius * FieldMap.Tile))
        {
            done = true;
            npc.Stride(Vector2.Zero);
            Arrived?.Invoke(Herd);
        }
    }

    /// <summary>Whether its feet fit at a spot: the middle and either side of them all on open ground.</summary>
    bool Fits(Vector2 at)
    {
        // Its hooves, not its whole width: trees only block across their trunks.
        var half = 4 * npc.Scale.X;
        return map!.CanStand(at) && map.CanStand(at + new Vector2(-half, 0)) && map.CanStand(at + new Vector2(half, 0))
               && map.CanStand(at + new Vector2(0, -4));
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);
}
