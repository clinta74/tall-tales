using System.Text.Json;
using TallTales.Core.Quests;

namespace TallTales.Core.Story;

/// <summary>How tall a deed was told at the campfire.</summary>
public enum TellingLevel
{
    Plain = 1,
    Tall = 2,
    Taller = 3,
}

/// <summary>
/// A deed the party can tell at a campfire: plainly, tall or taller. The way it was told is the
/// flag <c>told:{id}/plain</c> (or <c>tall</c>, <c>taller</c>); Wren's Tall Tale is made from them.
/// </summary>
/// <param name="Look">The character sheet shown when the deed comes up in the Tall Tale.</param>
/// <param name="Plain">How it goes, told plainly; likewise <paramref name="Tall"/> and <paramref name="Taller"/>.</param>
public sealed record TellingDef(string Id, string Name, string Look, string Plain, string Tall, string Taller)
{
    public string As(TellingLevel level) => level switch
    {
        TellingLevel.Taller => Taller,
        TellingLevel.Tall => Tall,
        _ => Plain,
    };

    /// <summary>The flag that says it was told that way.</summary>
    public string Flag(TellingLevel level) => $"told:{Id}/{level.ToString().ToLowerInvariant()}";
}

/// <summary>Every deed there is to tell, loaded from <c>game/data/tellings.json</c> in order.</summary>
public sealed class TellingBook
{
    readonly List<TellingDef> deeds = new();

    public IReadOnlyList<TellingDef> All => deeds;

    public bool Contains(string id) => deeds.Any(d => d.Id == id);

    /// <summary>How a deed was told, if it has been; the tallest way, if somehow more than one.</summary>
    public static TellingLevel? Told(TellingDef deed, WorldFlags flags) =>
        new[] { TellingLevel.Taller, TellingLevel.Tall, TellingLevel.Plain }.Cast<TellingLevel?>().FirstOrDefault(l => flags.Has(deed.Flag(l!.Value)));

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
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new FormatException($"{source}: needs an object of id → deed.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                var e = entry.Value;
                string Text(string name) =>
                    e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
                        ? s : throw new FormatException($"{source}: deed '{id}' needs a \"{name}\".");
                if (Contains(id)) throw new FormatException($"{source}: deed '{id}' is already defined.");
                deeds.Add(new TellingDef(id, Text("name"), Text("look"), Text("plain"), Text("tall"), Text("taller")));
            }
        }
    }
}

/// <summary>
/// Wren's Tall Tale, the Great Feat put together at the end from how the party's deeds were told:
/// the tallest-told deeds come first, and each one is a blow that hits harder the taller it was
/// told. Deeds never told aren't in it.
/// </summary>
public static class TallTale
{
    /// <summary>How many deeds the tale has room for.</summary>
    public const int MaxDeeds = 4;

    /// <summary>The deeds in the tale, tallest first, in the book's order between equals.</summary>
    public static IReadOnlyList<(TellingDef Deed, TellingLevel Level)> Compose(TellingBook book, WorldFlags flags) =>
        book.All
            .Select((deed, i) => (Deed: deed, Level: TellingBook.Told(deed, flags), Order: i))
            .Where(d => d.Level is not null)
            .OrderByDescending(d => d.Level).ThenBy(d => d.Order)
            .Take(MaxDeeds)
            .Select(d => (d.Deed, d.Level!.Value))
            .ToList();

    /// <summary>A deed's blow: plain hits at the base power, tall at half again, taller at double.</summary>
    public static int Power(TellingLevel level, int basePower) => basePower * ((int)level + 1) / 2;
}
