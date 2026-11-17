using TallTales.Core.Combat;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Save;
using TallTales.Core.Tactics;

namespace TallTales.Core.Tests;

public class ProgressionTests
{
    static readonly CharacterDef Wren = new("lead", "Wren", "lead", 100, 20, 10, 5, ["whirlwind"],
        new StatGrowth(10, 2, 2, 1), ["knife"]);

    static ItemBook Items()
    {
        var book = new ItemBook();
        book.Load("""
            {
              "tonic": { "name": "Tonic", "kind": "consumable", "heal": 50, "price": 20, "text": "t" },
              "salts": { "name": "Salts", "kind": "consumable", "revive": 0.4, "price": 45, "text": "t" },
              "coffee": { "name": "Coffee", "kind": "consumable", "energy": 15, "price": 15, "text": "t" },
              "knife": { "name": "Knife", "kind": "weapon", "attack": 2, "users": ["lead"], "text": "t" },
              "bowie": { "name": "Bowie", "kind": "weapon", "attack": 5, "price": 80, "users": ["lead"], "text": "t" },
              "axe": { "name": "Axe", "kind": "weapon", "attack": 6, "users": ["pete"], "text": "t" },
              "jacket": { "name": "Jacket", "kind": "armor", "defense": 3, "hp": 15, "price": 90, "text": "t" },
              "foot": { "name": "Foot", "kind": "charm", "defense": 1, "maxEnergy": 5, "text": "t" },
            }
            """, "test");
        return book;
    }

    [Fact]
    public void Levels_come_from_xp_and_bring_growth_with_them()
    {
        var wren = new PartyMemberState(Wren);
        Assert.Equal((1, 100, 20, 10, 5), (wren.Level, wren.MaxHp, wren.MaxEnergy, wren.Attack, wren.Defense));
        Assert.Equal(26, wren.XpToNext);

        Assert.Equal(0, wren.GainXp(25));
        Assert.Equal(1, wren.GainXp(1));
        Assert.Equal((2, 0, 110, 22, 12, 6), (wren.Level, wren.Xp, wren.MaxHp, wren.MaxEnergy, wren.Attack, wren.Defense));
        Assert.Equal(110, wren.Hp);

        // Enough for two more levels at once (39 + 54), with some left over.
        Assert.Equal(2, wren.GainXp(100));
        Assert.Equal((4, 7), (wren.Level, wren.Xp));
    }

    [Fact]
    public void A_level_up_adds_the_new_hp_to_what_they_have_but_doesnt_heal_the_rest()
    {
        var wren = new PartyMemberState(Wren);
        wren.Hp = 40;
        wren.GainXp(26);
        Assert.Equal(50, wren.Hp);

        var down = new PartyMemberState(Wren) { Hp = 0 };
        down.GainXp(26);
        Assert.True(down.IsKnockedOut);
    }

    [Fact]
    public void Gear_adds_its_stats_and_swapping_hands_back_the_old_piece()
    {
        var items = Items();
        var wren = new PartyMemberState(Wren);

        Assert.Null(wren.Equip(items["knife"]));
        Assert.Equal(12, wren.Attack);
        Assert.Equal(items["knife"], wren.Equip(items["bowie"]));
        Assert.Equal(15, wren.Attack);

        wren.Equip(items["jacket"]);
        Assert.Equal((115, 8), (wren.MaxHp, wren.Defense));
        wren.Hp = wren.MaxHp;
        Assert.Equal(items["jacket"], wren.Unequip(GearSlot.Armor));
        Assert.Equal(100, wren.Hp); // came down with the max

        Assert.Throws<InvalidOperationException>(() => wren.Equip(items["axe"]));
        Assert.Throws<InvalidOperationException>(() => wren.Equip(items["tonic"]));
    }

    [Fact]
    public void Item_book_reads_items_and_rejects_ones_that_make_no_sense()
    {
        var items = Items();
        Assert.Equal(GearSlot.Charm, items["foot"].Slot);
        Assert.Equal("+1 DEF, +5 EN", items["foot"].Effect);
        Assert.Equal("heals 50 HP", items["tonic"].Effect);
        Assert.False(items["axe"].CanEquip("lead"));
        Assert.True(items["jacket"].CanEquip("anyone"));

        void Rejects(string json, string reason)
        {
            var e = Assert.Throws<FormatException>(() => new ItemBook().Load(json, "test"));
            Assert.Contains(reason, e.Message);
        }
        Rejects("""{ "x": { "name": "X", "kind": "consumable", "text": "t" } }""", "does nothing");
        Rejects("""{ "x": { "name": "X", "kind": "weapon", "heal": 5, "text": "t" } }""", "is gear but");
        Rejects("""{ "x": { "name": "X", "kind": "hat", "text": "t" } }""", "unknown kind");
        Rejects("""{ "x": { "name": "X", "kind": "consumable", "revive": 2, "text": "t" } }""", "revive");
    }

    [Fact]
    public void Items_help_who_they_can_and_arent_wasted_on_who_they_cant()
    {
        var items = Items();
        var wren = new PartyMemberState(Wren);

        Assert.Equal("Wren doesn't need it", ItemRules.Use(items["tonic"], wren).Why);
        wren.Hp = 30;
        Assert.Equal(new ItemResult(true, Healed: 50), ItemRules.Use(items["tonic"], wren));
        Assert.Equal("Wren isn't knocked out", ItemRules.Use(items["salts"], wren).Why);

        wren.Hp = 0;
        Assert.Equal("Wren is knocked out", ItemRules.Use(items["tonic"], wren).Why);
        var revived = ItemRules.Use(items["salts"], wren);
        Assert.True(revived is { Used: true, Revived: true, Healed: 40 });

        wren.Energy = 0;
        Assert.Equal(15, ItemRules.Use(items["coffee"], wren).Energy);
        Assert.False(ItemRules.Use(items["knife"], wren).Used);
    }

    [Fact]
    public void The_pack_counts_items_and_buying_takes_money()
    {
        var items = Items();
        var pack = new Inventory { Money = 50 };

        Assert.True(pack.Buy(items["tonic"], 2));
        Assert.Equal((10, 2), (pack.Money, pack.Count("tonic")));
        Assert.False(pack.Buy(items["tonic"]));
        Assert.False(pack.Buy(items["knife"])); // no price: not for sale
        Assert.True(pack.Remove("tonic"));
        Assert.False(pack.Remove("tonic", 2));
        Assert.True(pack.Remove("tonic"));
        Assert.Empty(pack.Items);

        pack.Money -= 100;
        Assert.Equal(0, pack.Money);
    }

    [Fact]
    public void Shops_load_and_world_check_follows_items_everywhere()
    {
        var shops = new ShopBook();
        shops.Load("""{ "store": { "name": "Store", "items": ["tonic", "knife", "ghost"] } }""", "test");
        Assert.Equal(["tonic", "knife", "ghost"], shops["store"].Items);
        Assert.Throws<FormatException>(() => new ShopBook().Load("""{ "x": { "name": "X", "items": [] } }""", "test"));

        var characters = new CharacterBook();
        characters.Load("""{ "lead": { "name": "W", "look": "l", "hp": 1, "energy": 1, "attack": 1, "defense": 1, "starts": ["axe", "nothing"] } }""", "test");
        var enemies = new EnemyBook();
        enemies.Load("""
            { "j": { "name": "J", "look": "j", "hp": 1, "attack": 1, "defense": 1, "power": 1, "speed": 1, "chaseSpeed": 1,
                     "sight": 1, "attackRange": 1, "attackSpeed": 1, "xp": 6, "money": 4, "drop": "missing", "dropChance": 0.2 } }
            """, "test");
        Assert.Equal((6, 4, "missing", 0.2f), (enemies["j"].Xp, enemies["j"].Money, enemies["j"].Drop, enemies["j"].DropChance));

        var problems = WorldCheck.Problems(new GameContent { Characters = characters, Enemies = enemies, Items = Items(), Shops = shops });

        Assert.Contains(problems, p => p.Contains("starts with 'axe', which they can't equip"));
        Assert.Contains(problems, p => p.Contains("starts with 'nothing', which isn't an item"));
        Assert.Contains(problems, p => p.Contains("drops 'missing'"));
        Assert.Contains(problems, p => p.Contains("sells 'ghost'"));
        Assert.Contains(problems, p => p.Contains("sells 'knife', which has no price"));
        Assert.Contains(problems, p => p.Contains("Item 'axe' is for 'pete'"));
    }

    [Fact]
    public void Chests_give_once_and_only_chests_give_and_only_npcs_keep_shop()
    {
        var map = MapLayout.Parse("""
            { "id": "m", "rows": ["...."], "spawns": { "s": [0, 0] },
              "entities": [ { "kind": "chest", "id": "c", "at": [1, 0], "dialogue": "found", "repeat": "empty", "gives": "tonic" },
                            { "kind": "npc", "id": "mabel", "at": [2, 0], "dialogue": "hi", "shop": "store" } ] }
            """);
        var party = new PartyRoster(Wren);
        var flags = new WorldFlags();

        var first = EntityInteraction.Resolve("m", map.Entities[0], flags, party);
        Assert.Equal("tonic", first.Gives);
        flags.Set(first.Flag);
        Assert.Null(EntityInteraction.Resolve("m", map.Entities[0], flags, party).Gives);
        Assert.Equal("store", EntityInteraction.Resolve("m", map.Entities[1], flags, party).Shop);

        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""
            { "id": "m", "rows": [".."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "sign", "id": "x", "at": [1, 0], "dialogue": "d", "gives": "tonic" } ] }
            """));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""
            { "id": "m", "rows": [".."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "chest", "id": "x", "at": [1, 0], "dialogue": "d", "shop": "s" } ] }
            """));
    }

    [Fact]
    public void A_save_round_trips_the_party_pack_flags_and_gauge()
    {
        var items = Items();
        var characters = new CharacterBook();
        characters.Load("""
            { "lead": { "name": "Wren", "look": "lead", "hp": 100, "energy": 20, "attack": 10, "defense": 5, "growth": { "hp": 10 } },
              "pete": { "name": "Pete", "look": "lumberjack", "hp": 150, "energy": 15, "attack": 12, "defense": 7 } }
            """, "test");

        var party = new PartyRoster(characters.Lead);
        party.Join(characters["pete"]);
        party.SwitchLeader(1);
        var wren = party["lead"];
        wren.GainXp(31);
        wren.Equip(items["bowie"]);
        wren.Hp = 33;
        wren.Learn("axe_sweep");
        wren.Tactics.Aggression = Aggression.Reckless;
        wren.Tactics.Heal = HealAt.Never;
        var pack = new Inventory { Money = 77 };
        pack.Add("tonic", 3);
        var flags = new WorldFlags();
        flags.Set("road_cleared");
        var gauge = new LegendGauge { Value = 40 };

        var save = SaveGame.Capture(party, pack, flags, gauge) with { Map = "north", Place = "Northwoods", X = 12.5f, Y = 40, Facing = "Left" };
        var loaded = SaveGame.Read(SaveGame.Write(save));

        var back = SaveGame.RestoreParty(loaded, characters, items);
        var wren2 = back["lead"];
        Assert.Equal((2, 5, 33, 15), (wren2.Level, wren2.Xp, wren2.Hp, wren2.Attack));
        Assert.Equal(["axe_sweep"], wren2.Learned);
        Assert.Equal(Aggression.Reckless, wren2.Tactics.Aggression);
        Assert.Equal(HealAt.Never, wren2.Tactics.Heal);
        Assert.Equal("pete", back.Leader.Id);
        Assert.Equal(["lead", "pete"], back.Active.Select(m => m.Id));

        var pack2 = SaveGame.RestorePack(loaded, items);
        Assert.Equal((77, 3), (pack2.Money, pack2.Count("tonic")));
        Assert.True(SaveGame.RestoreFlags(loaded).Has("road_cleared"));
        Assert.Equal((40, "north", 12.5f, "Left"), (loaded.Gauge, loaded.Map, loaded.X, loaded.Facing));
    }

    [Fact]
    public void Broken_or_foreign_saves_are_refused()
    {
        Assert.Throws<FormatException>(() => SaveGame.Read("not json"));
        Assert.Throws<FormatException>(() => SaveGame.Read("""{ "version": 99, "map": "m", "members": [ {} ], "active": ["lead"] }"""));
        Assert.Throws<FormatException>(() => SaveGame.Read("""{ "version": 1, "map": "", "members": [], "active": [] }"""));
    }
}
