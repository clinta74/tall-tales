using System.Numerics;
using TallTales.Core.Tactics;

namespace TallTales.Core.Tests;

public class TacticsTests
{
    static readonly AllyView Leader = new("lead", new Vector2(100, 100), 1, false);

    static AllyView Me(Vector2 at, float hp = 1) => new("pete", at, hp, false);

    static EnemyView Enemy(ulong id, Vector2 at, int hp = 40, bool windingUp = false, string? target = null) =>
        new(id, at, hp, 40, windingUp, target);

    static Situation At(AllyView self, params EnemyView[] enemies) => new(self, Leader, [Leader, self], enemies);

    static TacticsSettings With(Aggression aggression = Aggression.Balanced, TargetPriority target = TargetPriority.Nearest,
        bool helpUp = true, RetreatAt retreat = RetreatAt.QuarterHp) =>
        new() { Aggression = aggression, Target = target, HelpUpAllies = helpUp, Retreat = retreat };

    /// <summary>A brain that never dodges and one that always does, to keep the dice out of tests that aren't about them.</summary>
    static CompanionBrain Brain(double roll = 0.99) => new(new FixedRandom(roll));

    [Fact]
    public void With_no_enemies_about_it_follows()
    {
        Assert.Equal(OrderKind.Follow, Brain().Decide(At(Me(new(90, 100))), With()).Kind);
    }

    [Fact]
    public void Walks_up_beside_an_enemy_near_the_leader_then_swings()
    {
        var enemy = Enemy(1, new Vector2(140, 100));
        var brain = Brain();

        var approach = brain.Decide(At(Me(new(90, 100)), enemy), With());
        Assert.Equal(OrderKind.MoveTo, approach.Kind);
        Assert.Equal(new Vector2(127, 100), approach.Point);

        var swing = brain.Decide(At(Me(new(126, 101)), enemy), With());
        Assert.Equal(OrderKind.Attack, swing.Kind);
        Assert.Equal(1ul, swing.Enemy);
        Assert.Equal(2, swing.ComboLength);
    }

    [Fact]
    public void Striking_spot_is_on_whichever_side_it_already_is()
    {
        var enemy = new Vector2(100, 100);
        Assert.Equal(new Vector2(87, 100), CompanionBrain.StrikingSpot(new(60, 110), enemy));
        Assert.Equal(new Vector2(100, 111), CompanionBrain.StrikingSpot(new(105, 140), enemy));
        Assert.Equal(new Vector2(100, 89), CompanionBrain.StrikingSpot(new(95, 60), enemy));
    }

    [Theory]
    [InlineData(Aggression.Reckless, true)]
    [InlineData(Aggression.Aggressive, true)]
    [InlineData(Aggression.Balanced, false)]
    [InlineData(Aggression.Defensive, false)]
    [InlineData(Aggression.Passive, false)]
    public void How_far_from_the_leader_it_will_go_depends_on_aggression(Aggression aggression, bool engages)
    {
        // 120 px from the leader: past Balanced's range, inside Aggressive's.
        var order = Brain().Decide(At(Me(new(100, 110)), Enemy(1, new Vector2(220, 100))), With(aggression));
        Assert.Equal(engages, order.Kind != OrderKind.Follow);
    }

    [Fact]
    public void Defensive_still_fights_what_comes_for_it_and_passive_never_does()
    {
        var comingForMe = Enemy(1, new Vector2(170, 100), target: "pete");

        Assert.NotEqual(OrderKind.Follow, Brain().Decide(At(Me(new(110, 100)), comingForMe), With(Aggression.Defensive)).Kind);
        Assert.Equal(OrderKind.Follow, Brain().Decide(At(Me(new(110, 100)), comingForMe), With(Aggression.Passive)).Kind);
    }

    [Fact]
    public void Throws_a_combo_as_long_as_its_aggression_says()
    {
        var enemy = Enemy(1, new Vector2(113, 100));
        int Swings(Aggression a) => Brain().Decide(At(Me(new(100, 100)), enemy), With(a)).ComboLength;

        Assert.Equal(3, Swings(Aggression.Reckless));
        Assert.Equal(2, Swings(Aggression.Balanced));
        Assert.Equal(1, Swings(Aggression.Defensive));
    }

    [Fact]
    public void Picks_the_nearest_or_the_weakest()
    {
        var near = Enemy(1, new Vector2(110, 110), hp: 30);
        var weak = Enemy(2, new Vector2(140, 100), hp: 5);
        var strong = Enemy(3, new Vector2(100, 150), hp: 40, target: "lead");
        var situation = At(Me(new(100, 100)), near, weak, strong) with { LeadersTarget = 2 };

        ulong Picks(TargetPriority p) => Brain().Decide(situation, With(target: p)).Enemy;

        Assert.Equal(1ul, Picks(TargetPriority.Nearest));
        Assert.Equal(2ul, Picks(TargetPriority.Weakest));
    }

    [Fact]
    public void Strongest_weakest_and_the_leaders_fights()
    {
        var a = Enemy(1, new Vector2(110, 110), hp: 30);
        var b = Enemy(2, new Vector2(140, 100), hp: 5);
        var c = Enemy(3, new Vector2(100, 150), hp: 40, target: "lead");
        var situation = At(Me(new(100, 100)), a, b, c) with { LeadersTarget = 2 };

        ulong Picks(TargetPriority p) => Brain().Decide(situation, With(target: p)).Enemy;

        Assert.Equal(3ul, Picks(TargetPriority.Strongest));
        Assert.Equal(2ul, Picks(TargetPriority.LeadersTarget));
        Assert.Equal(3ul, Picks(TargetPriority.LeadersAttacker));
    }

    [Fact]
    public void Sticks_with_its_target_rather_than_switching_to_a_nearer_one()
    {
        var brain = Brain();
        var first = Enemy(1, new Vector2(130, 100));
        var second = Enemy(2, new Vector2(150, 100));
        Assert.Equal(1ul, brain.Decide(At(Me(new(100, 100)), first, second), With()).Enemy);

        // Now the second one is nearer, but it keeps after the first.
        Assert.Equal(1ul, brain.Decide(At(Me(new(150, 110)), first with { Position = new(110, 100) }, second), With()).Enemy);
    }

    [Fact]
    public void Gives_up_chasing_past_the_leash()
    {
        var order = Brain().Decide(At(Me(new(200, 100)), Enemy(1, new Vector2(240, 100), target: "pete")), With(Aggression.Balanced));
        Assert.Equal(OrderKind.Follow, order.Kind);
    }

    [Fact]
    public void Falls_back_behind_the_leader_when_hurt_unless_reckless()
    {
        var self = Me(new(130, 100), hp: 0.2f);
        var enemy = Enemy(1, new Vector2(150, 100));

        var retreat = Brain().Decide(At(self, enemy), With());
        Assert.Equal(OrderKind.MoveTo, retreat.Kind);
        Assert.Equal(new Vector2(80, 100), retreat.Point);

        Assert.Equal(OrderKind.MoveTo, Brain().Decide(At(self, enemy), With(retreat: RetreatAt.Never)).Kind);
        Assert.NotEqual(new Vector2(80, 100), Brain().Decide(At(self, enemy), With(retreat: RetreatAt.Never)).Point);
        Assert.NotEqual(new Vector2(80, 100), Brain().Decide(At(self, enemy), With(Aggression.Reckless)).Point);
    }

    [Fact]
    public void Helps_up_a_fallen_ally_only_when_no_enemy_is_on_top_of_them()
    {
        var fallen = new AllyView("lead", new Vector2(100, 100), 0, true);
        var self = Me(new(80, 100));

        var safe = new Situation(self, fallen, [fallen, self], [Enemy(1, new Vector2(200, 100))]);
        var order = Brain().Decide(safe, With());
        Assert.Equal(OrderKind.HelpUp, order.Kind);
        Assert.Equal("lead", order.Ally);

        var unsafeToHelp = new Situation(self, fallen, [fallen, self], [Enemy(1, new Vector2(110, 100))]);
        Assert.NotEqual(OrderKind.HelpUp, Brain().Decide(unsafeToHelp, With()).Kind);
        Assert.NotEqual(OrderKind.HelpUp, Brain().Decide(safe, With(helpUp: false)).Kind);
    }

    [Fact]
    public void Dodges_a_wind_up_aimed_at_it_once_and_sideways()
    {
        var self = Me(new(100, 120));
        var windingUp = Enemy(1, new Vector2(130, 120), windingUp: true, target: "pete");
        var brain = Brain(roll: 0);

        var dodge = brain.Decide(At(self, windingUp), With());
        Assert.Equal(OrderKind.Dodge, dodge.Kind);
        Assert.Equal(0, dodge.Point.X, 0.001f);
        Assert.Equal(1, MathF.Abs(dodge.Point.Y), 0.001f);

        Assert.NotEqual(OrderKind.Dodge, brain.Decide(At(self, windingUp), With()).Kind);
        // Aimed at someone else: no reason to dodge.
        Assert.NotEqual(OrderKind.Dodge, Brain(roll: 0).Decide(At(self, windingUp with { TargetId = "lead" }), With()).Kind);
    }

    [Fact]
    public void How_often_it_dodges_depends_on_aggression()
    {
        var self = Me(new(100, 120));
        var windingUp = Enemy(1, new Vector2(130, 120), windingUp: true, target: "pete");

        // A roll of 0.5 dodges for Balanced (0.6) but not Aggressive (0.35).
        Assert.Equal(OrderKind.Dodge, Brain(roll: 0.5).Decide(At(self, windingUp), With(Aggression.Balanced)).Kind);
        Assert.NotEqual(OrderKind.Dodge, Brain(roll: 0.5).Decide(At(self, windingUp), With(Aggression.Aggressive)).Kind);
    }

    sealed class FixedRandom(double roll) : Random
    {
        public override double NextDouble() => roll;
        public override int Next(int maxValue) => 0;
    }
}
