using System.Numerics;
using TallTales.Core.Party;
using TallTales.Core.Tactics;
using TallTales.Core.Techs;

namespace TallTales.Core.Tests;

public class TechTests
{
    static TechDef Strike(string id = "chop", int cost = 8, int power = 10, string user = "pete") =>
        new(id, id, "", [user], cost, 3, TechEffect.Damage, TechArea.Front, power, 100, 20, 16, 0.1f, 0.1f, 0.2f);

    static TechDef Heal(string id = "mend", int cost = 10, float reach = 50) =>
        new(id, id, "", ["pete"], cost, 8, TechEffect.Heal, TechArea.Around, 30, 0, reach, 0, 0.2f, 0.05f, 0.3f);

    static TechDef Combo(int cost = 10) =>
        new("saw", "saw", "", ["lead", "pete"], cost, 6, TechEffect.Damage, TechArea.Between, 20, 100, 0, 16, 0.3f, 0.3f, 0.3f, PartnerRange: 96);

    static PartyMemberState Member(string id = "pete", int energy = 20) =>
        new(new CharacterDef(id, id, "x", 100, energy));

    [Fact]
    public void Book_reads_techs_and_checks_their_shape()
    {
        var book = new TechBook();
        book.Load("""
            {
              "chop": { "name": "Chop", "text": "t", "users": ["pete"], "cost": 8, "cooldown": 4, "effect": "damage", "area": "front",
                        "power": 18, "knockback": 260, "reach": 30, "width": 24, "windUp": 0.3, "active": 0.1, "recover": 0.4 },
              "saw": { "name": "Saw", "text": "t", "users": ["lead", "pete"], "cost": 10, "cooldown": 6, "effect": "damage", "area": "between",
                       "power": 22, "width": 16, "partnerRange": 96, "windUp": 0.3, "active": 0.35, "recover": 0.35 },
            }
            """, "test");

        Assert.Equal(TechArea.Front, book["chop"].Area);
        Assert.False(book["chop"].IsCombo);
        Assert.True(book["saw"].IsCombo);
        Assert.Equal(["saw"], book.CombosFor("lead").Select(t => t.Id));

        void Rejects(string json, string reason)
        {
            var e = Assert.Throws<FormatException>(() => new TechBook().Load(json, "test"));
            Assert.Contains(reason, e.Message);
        }
        const string ok = "\"name\": \"N\", \"text\": \"t\", \"cost\": 1, \"cooldown\": 1, \"power\": 1, \"windUp\": 0, \"active\": 0.1, \"recover\": 0";
        Rejects($$"""{ "x": { {{ok}}, "users": [], "effect": "damage", "area": "around", "reach": 9 } }""", "users");
        Rejects($$"""{ "x": { {{ok}}, "users": ["a"], "effect": "zap", "area": "around", "reach": 9 } }""", "unknown effect");
        Rejects($$"""{ "x": { {{ok}}, "users": ["a"], "effect": "damage", "area": "between", "width": 9 } }""", "between");
        Rejects($$"""{ "x": { {{ok}}, "users": ["a", "b"], "effect": "damage", "area": "between", "width": 9 } }""", "partnerRange");
        Rejects($$"""{ "x": { {{ok}}, "users": ["a"], "effect": "damage", "area": "front", "reach": 9 } }""", "width");
    }

    [Fact]
    public void A_tech_needs_energy_no_cooldown_and_a_user_on_their_feet()
    {
        var pete = Member(energy: 20);
        var chop = Strike(cost: 8);

        Assert.Equal(TechReadiness.Ready, TechRules.Check(pete, chop));
        TechRules.Spend(pete, chop);
        Assert.Equal(12, pete.Energy);
        Assert.Equal(TechReadiness.CoolingDown, TechRules.Check(pete, chop));

        pete.Tick(3, energyPerSecond: 0);
        Assert.Equal(TechReadiness.Ready, TechRules.Check(pete, chop));

        pete.Energy = 7;
        Assert.Equal(TechReadiness.NotEnoughEnergy, TechRules.Check(pete, chop));
        pete.Hp = 0;
        Assert.Equal(TechReadiness.Down, TechRules.Check(pete, chop));
    }

    [Fact]
    public void Energy_trickles_back_but_not_while_knocked_out_and_resting_clears_cooldowns()
    {
        var pete = Member(energy: 20);
        pete.Energy = 0;

        for (var i = 0; i < 10; i++) pete.Tick(0.25f, energyPerSecond: 2);
        Assert.Equal(5, pete.Energy);

        pete.Hp = 0;
        pete.Tick(10, energyPerSecond: 2);
        Assert.Equal(5, pete.Energy);

        pete.StartCooldown("chop", 5);
        pete.Restore();
        Assert.Equal(0, pete.CooldownLeft("chop"));
        Assert.Equal(20, pete.Energy);
    }

    [Fact]
    public void A_combo_needs_the_partner_up_close_with_energy_to_spare()
    {
        var wren = Member("lead");
        var pete = Member("pete");
        var saw = Combo(cost: 10);

        Assert.Equal(TechReadiness.Ready, TechRules.CheckCombo(wren, pete, saw, 50));
        Assert.Equal(TechReadiness.PartnerTooFar, TechRules.CheckCombo(wren, pete, saw, 120));
        Assert.Equal(TechReadiness.NoPartner, TechRules.CheckCombo(wren, null, saw, 0));

        pete.Energy = 4;
        Assert.Equal(TechReadiness.PartnerNotReady, TechRules.CheckCombo(wren, pete, saw, 50));
        pete.Hp = 0;
        Assert.Equal(TechReadiness.NoPartner, TechRules.CheckCombo(wren, pete, saw, 50));
        Assert.Equal("Pete too far", TechRules.Describe(TechReadiness.PartnerTooFar, 0, "Pete"));
        Assert.Equal("ready in 3s", TechRules.Describe(TechReadiness.CoolingDown, 2.2f, null));
    }

    // ---- Companions and techs -------------------------------------------------------------------

    static readonly AllyView Leader = new("lead", new Vector2(100, 100), 1, false);

    static Situation Fight(AllyView self, params EnemyView[] enemies) => new(self, Leader, [Leader, self], enemies);

    static EnemyView Enemy(Vector2 at) => new(1, at, 40, 40, false, null);

    static CompanionBrain Brain() => new(new Random(1));

    static TechKit Kit(int energy, int max = 20, int reserve = 0, params TechOption[] techs) => new(energy, max, reserve, techs);

    [Theory]
    [InlineData(Aggression.Aggressive, 8, true)]
    [InlineData(Aggression.Balanced, 12, true)]
    [InlineData(Aggression.Balanced, 9, false)]
    [InlineData(Aggression.Defensive, 19, false)]
    [InlineData(Aggression.Defensive, 20, true)]
    [InlineData(Aggression.Passive, 20, false)]
    public void Spends_energy_on_an_attack_tech_as_its_aggression_allows(Aggression aggression, int energy, bool usesTech)
    {
        var self = new AllyView("pete", new Vector2(100, 100), 1, false);
        var order = Brain().Decide(Fight(self, Enemy(new Vector2(113, 100))), new TacticsSettings { Aggression = aggression },
            Kit(energy, techs: new TechOption(Strike(), true)));

        Assert.Equal(usesTech, order.Kind == OrderKind.UseTech);
        if (usesTech) Assert.Equal("chop", order.Tech);
    }

    [Fact]
    public void Picks_the_hardest_hitting_ready_tech_and_keeps_a_combo_reserve_when_told()
    {
        var self = new AllyView("pete", new Vector2(100, 100), 1, false);
        var fight = Fight(self, Enemy(new Vector2(113, 100)));
        var aggressive = new TacticsSettings { Aggression = Aggression.Aggressive };
        TechOption[] techs = [new(Strike("light", cost: 4, power: 8), true), new(Strike("heavy", cost: 8, power: 18), true), new(Strike("big", power: 30), false)];

        Assert.Equal("heavy", Brain().Decide(fight, aggressive, Kit(20, techs: techs)).Tech);

        aggressive.SaveForCombos = true;
        Assert.Equal("light", Brain().Decide(fight, aggressive, Kit(14, reserve: 10, techs: techs)).Tech);
        Assert.Equal(OrderKind.Attack, Brain().Decide(fight, aggressive, Kit(12, reserve: 10, techs: techs)).Kind);
    }

    [Fact]
    public void Heals_the_worst_hurt_ally_below_the_line_walking_into_reach_first()
    {
        var self = new AllyView("pete", new Vector2(100, 100), 0.9f, false);
        var hurt = new AllyView("lead", new Vector2(200, 100), 0.3f, false);
        var situation = new Situation(self, hurt, [hurt, self], [Enemy(new Vector2(300, 300))]);
        var kit = Kit(20, techs: new TechOption(Heal(reach: 50), true));

        var walk = Brain().Decide(situation, new TacticsSettings(), kit);
        Assert.Equal(OrderKind.MoveTo, walk.Kind);
        Assert.Equal(hurt.Position, walk.Point);

        var close = situation with { Self = self with { Position = new Vector2(170, 100) } };
        var heal = Brain().Decide(close, new TacticsSettings(), kit);
        Assert.Equal(OrderKind.UseTech, heal.Kind);
        Assert.Equal("mend", heal.Tech);

        Assert.NotEqual(OrderKind.UseTech, Brain().Decide(close, new TacticsSettings { Heal = HealAt.QuarterHp }, kit).Kind);
        Assert.NotEqual(OrderKind.UseTech, Brain().Decide(close, new TacticsSettings(), Kit(20, techs: new TechOption(Heal(), false))).Kind);
    }
}
