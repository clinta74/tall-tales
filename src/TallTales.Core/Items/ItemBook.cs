using System.Text.Json;

namespace TallTales.Core.Items;

public enum ItemKind { Consumable, Weapon, Armor, Charm }

/// <summary>The three things a character can wear or carry into a fight.</summary>
public enum GearSlot { Weapon, Armor, Charm }

/// <summary>Something for the pack: a consumable, or gear for one of the three slots.</summary>
/// <param name="Text">A line for menus saying what it does.</param>
/// <param name="Price">What a shop charges; 0 for things no shop sells.</param>
/// <param name="Heal">HP restored (consumables).</param>
/// <param name="Revive">Gets a knocked-out member up with this fraction of their HP (consumables).</param>
/// <param name="Energy">Energy restored (consumables).</param>
/// <param name="Attack">Bonus to attack while equipped.</param>
/// <param name="Defense">Bonus to defense while equipped.</param>
/// <param name="Hp">Bonus to max HP while equipped.</param>
/// <param name="MaxEnergy">Bonus to max energy while equipped.</param>
/// <param name="Users">Who can equip it; empty for anyone.</param>
public sealed record ItemDef(
    string Id, string Name, string Text, ItemKind Kind, int Price,
    int Heal = 0, float Revive = 0, int Energy = 0,
    int Attack = 0, int Defense = 0, int Hp = 0, int MaxEnergy = 0, IReadOnlyList<string>? Users = null)
{
    public IReadOnlyList<string> Users { get; init; } = Users ?? [];

    public bool IsGear => Kind != ItemKind.Consumable;

    public GearSlot? Slot => Kind switch
    {
        ItemKind.Weapon => GearSlot.Weapon,
        ItemKind.Armor => GearSlot.Armor,
        ItemKind.Charm => GearSlot.Charm,
        _ => null,
    };

    public bool CanEquip(string characterId) => IsGear && (Users.Count == 0 || Users.Contains(characterId));

    /// <summary>A short summary of what it does, for menus: "+3 ATK", "Heals 50 HP".</summary>
    public string Effect
    {
        get
        {
            var parts = new List<string>();
            if (Heal > 0) parts.Add($"heals {Heal} HP");
            if (Revive > 0) parts.Add($"revives with {Revive:P0} HP");
            if (Energy > 0) parts.Add($"{Energy} energy");
            if (Attack != 0) parts.Add($"{Attack:+0;-0} ATK");
            if (Defense != 0) parts.Add($"{Defense:+0;-0} DEF");
            if (Hp != 0) parts.Add($"{Hp:+0;-0} HP");
            if (MaxEnergy != 0) parts.Add($"{MaxEnergy:+0;-0} EN");
            return string.Join(", ", parts);
        }
    }
}

/// <summary>Every item, loaded from <c>game/data/items.json</c>: an object of id → item.</summary>
public sealed class ItemBook
{
    readonly Dictionary<string, ItemDef> items = new();

    public ItemDef this[string id] =>
        items.TryGetValue(id, out var item) ? item : throw new KeyNotFoundException($"No item called '{id}'.");

    public bool Contains(string id) => items.ContainsKey(id);

    public IEnumerable<ItemDef> All => items.Values;

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new FormatException($"{source}: isn't valid JSON: {e.Message}");
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new FormatException($"{source}: items file must be an object of id → item.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                if (items.ContainsKey(entry.Name)) throw new FormatException($"{source}: item '{entry.Name}' is already defined.");
                items[entry.Name] = Read(entry.Name, entry.Value, source);
            }
        }
    }

    static ItemDef Read(string id, JsonElement e, string source)
    {
        T Fail<T>(string what) => throw new FormatException($"{source}: item '{id}' {what}.");
        if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");

        string Text(string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : Fail<string>($"needs a \"{name}\"");
        int Whole(string name, bool signed = false)
        {
            if (!e.TryGetProperty(name, out var v)) return 0;
            return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && (signed || n >= 0) ? n : Fail<int>($"needs a whole \"{name}\"");
        }

        var kind = Text("kind") switch
        {
            "consumable" => ItemKind.Consumable,
            "weapon" => ItemKind.Weapon,
            "armor" => ItemKind.Armor,
            "charm" => ItemKind.Charm,
            var other => Fail<ItemKind>($"has an unknown kind '{other}'"),
        };
        var revive = e.TryGetProperty("revive", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetSingle() : 0;
        if (revive is < 0 or > 1) Fail<bool>("needs a \"revive\" between 0 and 1");
        var users = e.TryGetProperty("users", out var u) && u.ValueKind == JsonValueKind.Array
            ? u.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
            : [];

        var item = new ItemDef(id, Text("name"), Text("text"), kind, Whole("price"),
            Whole("heal"), revive, Whole("energy"),
            Whole("attack", signed: true), Whole("defense", signed: true), Whole("hp", signed: true), Whole("maxEnergy", signed: true), users);
        if (kind == ItemKind.Consumable && item.Heal == 0 && item.Revive == 0 && item.Energy == 0) Fail<bool>("is a consumable that does nothing");
        if (kind != ItemKind.Consumable && (item.Heal != 0 || item.Revive != 0 || item.Energy != 0)) Fail<bool>("is gear but heals, revives or restores energy");
        return item;
    }
}

/// <summary>The party's pack: how many of each item, and their money.</summary>
public sealed class Inventory
{
    readonly Dictionary<string, int> counts = new();
    int money;

    public int Money
    {
        get => money;
        set => money = Math.Max(0, value);
    }

    public int Count(string itemId) => counts.GetValueOrDefault(itemId);

    /// <summary>Item ids with how many, in the order first picked up.</summary>
    public IEnumerable<(string Id, int Count)> Items => counts.Select(c => (c.Key, c.Value));

    public void Add(string itemId, int count = 1)
    {
        if (count <= 0) return;
        counts[itemId] = Count(itemId) + count;
    }

    /// <returns>Whether there were enough to take.</returns>
    public bool Remove(string itemId, int count = 1)
    {
        if (Count(itemId) < count) return false;
        counts[itemId] -= count;
        if (counts[itemId] == 0) counts.Remove(itemId);
        return true;
    }

    /// <summary>Pays for an item and adds it.</summary>
    /// <returns>Whether there was money enough.</returns>
    public bool Buy(ItemDef item, int count = 1)
    {
        var cost = item.Price * count;
        if (item.Price <= 0 || money < cost) return false;
        money -= cost;
        Add(item.Id, count);
        return true;
    }
}
