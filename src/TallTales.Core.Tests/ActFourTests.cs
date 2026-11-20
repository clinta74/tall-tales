using System.Numerics;
using TallTales.Core.Combat;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Techs;

namespace TallTales.Core.Tests;

public class ActFourTests
{
    const string Plains = """
        {
          "id": "dust_bowl", "rows": [ "uuwwnn", "uuwwnn", "VVVVnk", "nnnnMM" ],
          "spawns": { "in": [0, 0] },
          "weather": [ { "kind": "dust", "wind": [30, 0], "until": "fog_loosed" },
                       { "kind": "fog", "flag": "fog_loosed", "until": "storm_beaten" },
                       { "kind": "rain", "flag": "storm_beaten", "until": "febold_blessing" } ],
          "entities": [ { "kind": "thing", "id": "post", "at": [1, 1], "look": "lasso_post", "dialogue": "need_a_rope",
                          "swing": [1, 3], "swingWith": "sue" } ]
        }
        """;

    [Fact]
    public void Weather_follows_the_story()
    {
        var map = MapLayout.Parse(Plains);
        var flags = new WorldFlags();

        var dust = map.WeatherFor(flags);
        Assert.Equal(WeatherKind.Dust, dust.Kind);
        Assert.Equal((30f, 0f), (dust.WindX, dust.WindY));
        Assert.True(dust.Blows);

        flags.Set("fog_loosed");
        Assert.Equal(WeatherKind.Fog, map.WeatherFor(flags).Kind);
        flags.Set("storm_beaten");
        Assert.Equal(WeatherKind.Rain, map.WeatherFor(flags).Kind);
        flags.Set("febold_blessing");
        Assert.Equal(Weather.Clear, map.WeatherFor(flags));

        // A patched map keeps its weather.
        Assert.Equal(WeatherKind.Rain, MapLayout.Parse(Plains.Replace("\"spawns\"", "\"changes\": [ { \"flag\": \"x\", \"at\": [0, 0], \"rows\": [ \"u\" ] } ], \"spawns\""))
            .Patched(Flags("x")).WeatherFor(Flags("fog_loosed", "storm_beaten")).Kind);
    }

    static WorldFlags Flags(params string[] set)
    {
        var flags = new WorldFlags();
        foreach (var f in set) flags.Set(f);
        return flags;
    }

    [Fact]
    public void Each_kind_of_weather_has_its_own_effect()
    {
        Assert.True(new Weather(WeatherKind.Fog).SightScale < new Weather(WeatherKind.Dust).SightScale);
        Assert.True(new Weather(WeatherKind.Dust).SightScale < 1);
        Assert.Equal(1, Weather.Clear.SightScale);
        Assert.True(new Weather(WeatherKind.Rain).SpeedScale < 1);
        Assert.Equal(1, new Weather(WeatherKind.Fog).SpeedScale);
        Assert.False(new Weather(WeatherKind.Fog).Blows);

        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Plains.Replace("\"kind\": \"dust\"", "\"kind\": \"hail\"")));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Plains.Replace("[30, 0]", "[30]")));
    }

    [Fact]
    public void Plains_and_desert_tiles()
    {
        var map = MapLayout.Parse(Plains);
        Assert.Equal(TileKind.Dust, map.CellAt(new(0, 0)).Ground);
        Assert.True(map.IsWalkable(new(2, 0)));
        Assert.True(map.IsWalkable(new(4, 0)));
        Assert.False(map.IsWalkable(new(0, 2)));
        Assert.False(map.IsWalkable(new(4, 3)));
        Assert.Equal(TileKind.Cactus, map.CellAt(new(5, 2)).Object);
        Assert.False(map.IsWalkable(new(5, 2)));
    }

    static readonly CharacterDef Wren = new(CharacterBook.LeadId, "Wren", "wren", 100, 20);
    static readonly CharacterDef Sue = new("sue", "Sluefoot Sue", "sue", 100, 20);

    [Fact]
    public void Only_someone_with_a_rope_can_swing_across()
    {
        var map = MapLayout.Parse(Plains);
        var post = map.Entities[0];
        var party = new PartyRoster(Wren);

        var alone = EntityInteraction.Resolve(map.Id, post, new WorldFlags(), party);
        Assert.Null(alone.SwingTo);
        Assert.Equal("need_a_rope", alone.Dialogue);

        party.Join(Sue);
        var roped = EntityInteraction.Resolve(map.Id, post, new WorldFlags(), party);
        Assert.Equal(new GridPoint(1, 3), roped.SwingTo);
    }

    [Fact]
    public void A_swing_needs_somewhere_to_land_and_someone_to_rope()
    {
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Plains.Replace("\"swing\": [1, 3]", "\"swing\": [1, 2]")));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Plains.Replace(", \"swingWith\": \"sue\"", "")));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Plains.Replace("\"kind\": \"thing\"", "\"kind\": \"sign\"")));
    }

    [Fact]
    public void A_lasso_pulls_and_a_hogtie_holds()
    {
        var book = new TechBook();
        book.Load("""
            {
              "lasso": { "name": "Lasso", "text": "t", "users": ["sue"], "cost": 6, "cooldown": 3, "effect": "damage", "area": "front",
                         "power": 8, "reach": 96, "width": 12, "pulls": true, "windUp": 0.2, "active": 0.15, "recover": 0.3 },
              "hogtie": { "name": "Hogtie", "text": "t", "users": ["sue"], "cost": 9, "cooldown": 6, "effect": "damage", "area": "front",
                          "power": 10, "reach": 24, "width": 20, "stuns": 2.5, "windUp": 0.3, "active": 0.1, "recover": 0.3 },
              "fog": { "name": "Fog Bank", "text": "t", "users": ["lead"], "cost": 10, "cooldown": 8, "effect": "damage", "area": "around",
                       "power": 4, "reach": 64, "blinds": 5, "windUp": 0.3, "active": 0.1, "recover": 0.3 }
            }
            """, "test");

        Assert.True(book["lasso"].Pulls);
        Assert.False(book["hogtie"].Pulls);
        Assert.Equal(2.5f, book["hogtie"].Stuns);
        Assert.Equal(5f, book["fog"].Blinds);
        Assert.Throws<FormatException>(() => new TechBook().Load("""
            { "x": { "name": "X", "text": "t", "users": ["a"], "cost": 1, "cooldown": 1, "effect": "heal", "area": "around",
                     "power": 1, "reach": 9, "pulls": true, "windUp": 0, "active": 0.1, "recover": 0 } }
            """, "test"));
    }

    [Fact]
    public void A_pull_brings_them_to_a_stop_just_short_of_the_puller()
    {
        const float friction = 800;
        foreach (var distance in new[] { 40f, 90f })
        {
            var speed = TechRules.PullSpeed(distance, friction);
            // Sliding to a stop from that speed covers v² / 2f.
            var slid = speed * speed / (2 * friction);
            Assert.Equal(distance - 16, slid, 2);
        }
        Assert.Equal(0, TechRules.PullSpeed(10, friction));
    }

    static EnemyDef Critter() => new("critter", "Critter", "jackalope", MaxHp: 30, Attack: 8, Defense: 4, Power: 6,
        Speed: 40, ChaseSpeed: 70, Sight: 80, AttackRange: 30, AttackSpeed: 200, WindUp: 0.5f, AttackTime: 0.3f, Recover: 0.8f);

    static readonly Vector2 Home = new(100, 100);

    [Fact]
    public void Enemies_see_half_as_far_behind_them()
    {
        var behind = Home + new Vector2(-60, 0);
        var lookingAway = new EnemyBrain(Critter(), new Random(1));
        Assert.NotEqual(EnemyMood.Notice, lookingAway.Think(new Senses(Home, Home, behind, Facing: new Vector2(1, 0)), 0.01f).Mood);
        var lookingRound = new EnemyBrain(Critter(), new Random(1));
        Assert.Equal(EnemyMood.Notice, lookingRound.Think(new Senses(Home, Home, behind, Facing: new Vector2(-1, 0)), 0.01f).Mood);
        var close = new EnemyBrain(Critter(), new Random(1));
        Assert.Equal(EnemyMood.Notice, close.Think(new Senses(Home, Home, Home + new Vector2(-20, 0), Facing: new Vector2(1, 0)), 0.01f).Mood);
    }

    [Fact]
    public void Fog_cuts_how_far_enemies_see()
    {
        var target = Home + new Vector2(60, 0);
        var clear = new EnemyBrain(Critter(), new Random(1));
        Assert.Equal(EnemyMood.Notice, clear.Think(new Senses(Home, Home, target), 0.01f).Mood);

        var fogged = new EnemyBrain(Critter(), new Random(1)) { SightScale = new Weather(WeatherKind.Fog).SightScale };
        for (var i = 0; i < 300; i++)
            Assert.NotEqual(EnemyMood.Notice, fogged.Think(new Senses(Home, Home, target), 1 / 60f).Mood);
        Assert.Equal(EnemyMood.Notice, fogged.Think(new Senses(Home, Home, Home + new Vector2(20, 0)), 0.01f).Mood);
    }

    [Fact]
    public void A_blinded_enemy_loses_the_party_until_it_can_see_again()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        var target = Home + new Vector2(60, 0);
        brain.Think(new Senses(Home, Home, target), 0.01f);
        for (var i = 0; i < 40; i++) brain.Think(new Senses(Home, Home, target), 1 / 60f);
        Assert.Equal(EnemyMood.Chase, brain.Mood);

        brain.Blind(2);
        Assert.True(brain.IsBlind);
        Assert.Equal(EnemyMood.Wander, brain.Think(new Senses(Home, Home, target), 1 / 60f).Mood);
        // Standing right next to it, still unseen while the fog's in its eyes.
        for (var i = 0; i < 90; i++)
            Assert.NotEqual(EnemyMood.Notice, brain.Think(new Senses(Home, Home, Home + new Vector2(10, 0)), 1 / 60f).Mood);

        for (var i = 0; i < 240 && brain.Mood != EnemyMood.Notice; i++) brain.Think(new Senses(Home, Home, Home + new Vector2(10, 0)), 1 / 60f);
        Assert.False(brain.IsBlind);
        Assert.Equal(EnemyMood.Notice, brain.Mood);
    }

    [Fact]
    public void Legends_can_bring_weather_and_cyclones()
    {
        var book = new LegendBook();
        book.Load("""
            { "febold": { "name": "Febold Feboldson", "feat": "Weather-Maker", "featText": "t", "quest": "q", "attack": 1, "power": 30,
                          "look": "febold", "style": "weather", "blind": 6 },
              "pecos": { "name": "Pecos Bill", "feat": "Rides the Cyclone", "featText": "t", "quest": "q", "attack": 1, "power": 40,
                         "look": "pecos_bill", "style": "cyclone" } }
            """, "test");

        Assert.Equal(("weather", 6f), (book["febold"].Style, book["febold"].Blind));
        Assert.Equal(("cyclone", 0f), (book["pecos"].Style, book["pecos"].Blind));
    }
}
