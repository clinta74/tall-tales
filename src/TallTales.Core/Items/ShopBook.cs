using System.Text.Json;

namespace TallTales.Core.Items;

/// <summary>A shop: a name over the counter and what it sells, in shelf order.</summary>
public sealed record ShopDef(string Id, string Name, IReadOnlyList<string> Items);

/// <summary>Every shop, loaded from <c>game/data/shops.json</c>: an object of id → <c>{"name", "items"}</c>.</summary>
public sealed class ShopBook
{
    readonly Dictionary<string, ShopDef> shops = new();

    public ShopDef this[string id] =>
        shops.TryGetValue(id, out var shop) ? shop : throw new KeyNotFoundException($"No shop called '{id}'.");

    public bool Contains(string id) => shops.ContainsKey(id);

    public IEnumerable<ShopDef> All => shops.Values;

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
                throw new FormatException($"{source}: shops file must be an object of id → shop.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                var e = entry.Value;
                if (shops.ContainsKey(id)) throw new FormatException($"{source}: shop '{id}' is already defined.");
                var name = e.ValueKind == JsonValueKind.Object && e.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                if (string.IsNullOrEmpty(name)) throw new FormatException($"{source}: shop '{id}' needs a \"name\".");
                if (!e.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0 ||
                    items.EnumerateArray().Any(i => i.ValueKind != JsonValueKind.String))
                    throw new FormatException($"{source}: shop '{id}' needs a list of \"items\".");
                shops[id] = new ShopDef(id, name, items.EnumerateArray().Select(i => i.GetString()!).ToList());
            }
        }
    }
}
