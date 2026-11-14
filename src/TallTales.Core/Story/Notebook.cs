using System.Text.Json;
using TallTales.Core.Quests;

namespace TallTales.Core.Story;

/// <summary>
/// One of Gran's tall tales in her notebook, and what Wren found out about it.
/// </summary>
/// <param name="Title">The tale's name, as Gran wrote it.</param>
/// <param name="Gran">The tale as Gran told it, a paragraph per entry.</param>
/// <param name="Truth">What really happened, in Wren's hand underneath, once found out.</param>
/// <param name="Shows">The flag that puts the page in the notebook.</param>
/// <param name="Found">The flag that adds Wren's truth.</param>
/// <param name="More">More of the truth, found later on, each added under the rest once its flag is set.</param>
public sealed record NotebookEntry(string Id, string Title, IReadOnlyList<string> Gran, IReadOnlyList<string> Truth, string Shows, string Found,
    IReadOnlyList<NotebookTruth>? More = null)
{
    public IReadOnlyList<NotebookTruth> More { get; init; } = More ?? [];
}

/// <summary>A piece of what really happened, written in once <paramref name="Found"/> is set.</summary>
public sealed record NotebookTruth(string Found, IReadOnlyList<string> Truth);

/// <summary>A notebook page as the player sees it now.</summary>
/// <param name="Truth">What Wren has found out so far, a paragraph per entry; empty if nothing yet.</param>
public sealed record NotebookPage(NotebookEntry Entry, IReadOnlyList<string> Truth)
{
    /// <summary>Whether Wren has written anything of what really happened under it.</summary>
    public bool TruthFound => Truth.Count > 0;

    /// <summary>Whether every piece of the truth is in.</summary>
    public bool Complete { get; init; }
}

/// <summary>
/// Gran's notebook of tall tales, loaded from <c>game/data/notebook.json</c> (an ordered list of
/// entries). Pages appear as their flags are set; the truth under each fills in as Wren finds out.
/// </summary>
public sealed class Notebook
{
    /// <summary>Set when Wren picks the notebook up; until then there's no notebook to read.</summary>
    public const string HasFlag = "has_notebook";

    readonly List<NotebookEntry> entries = new();

    public IReadOnlyList<NotebookEntry> All => entries;

    /// <summary>The pages showing now, in order.</summary>
    public IReadOnlyList<NotebookPage> Pages(WorldFlags flags) =>
        entries.Where(e => flags.Has(e.Shows)).Select(e => Page(e, flags)).ToList();

    static NotebookPage Page(NotebookEntry entry, WorldFlags flags)
    {
        var pieces = new[] { new NotebookTruth(entry.Found, entry.Truth) }.Concat(entry.More).ToList();
        var found = pieces.Where(p => flags.Has(p.Found)).ToList();
        return new NotebookPage(entry, found.SelectMany(p => p.Truth).ToList()) { Complete = found.Count == pieces.Count };
    }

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
            if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new FormatException($"{source}: needs a list of entries.");
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                string Text(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
                        ? s : throw new FormatException($"{source}: each entry needs a \"{name}\".");
                IReadOnlyList<string> Paragraphs(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() > 0
                        ? v.EnumerateArray().Select(p => p.GetString() ?? "").ToList()
                        : throw new FormatException($"{source}: entry '{Text("id")}' needs \"{name}\" as a list of paragraphs.");
                var id = Text("id");
                if (entries.Any(x => x.Id == id)) throw new FormatException($"{source}: entry '{id}' is already defined.");
                var more = new List<NotebookTruth>();
                if (e.TryGetProperty("more", out var m))
                {
                    if (m.ValueKind != JsonValueKind.Array) throw new FormatException($"{source}: entry '{id}' needs \"more\" as a list.");
                    foreach (var piece in m.EnumerateArray())
                    {
                        var found = piece.TryGetProperty("found", out var f) && f.GetString() is { Length: > 0 } fs
                            ? fs : throw new FormatException($"{source}: each of entry '{id}'s \"more\" needs a \"found\".");
                        var truth = piece.TryGetProperty("truth", out var t) && t.ValueKind == JsonValueKind.Array && t.GetArrayLength() > 0
                            ? t.EnumerateArray().Select(p => p.GetString() ?? "").ToList()
                            : throw new FormatException($"{source}: each of entry '{id}'s \"more\" needs \"truth\" as a list of paragraphs.");
                        more.Add(new NotebookTruth(found, truth));
                    }
                }
                entries.Add(new NotebookEntry(id, Text("title"), Paragraphs("gran"), Paragraphs("truth"), Text("shows"), Text("found"), more));
            }
        }
    }
}
