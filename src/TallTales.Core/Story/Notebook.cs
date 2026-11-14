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
public sealed record NotebookEntry(string Id, string Title, IReadOnlyList<string> Gran, IReadOnlyList<string> Truth, string Shows, string Found);

/// <summary>A notebook page as the player sees it now.</summary>
/// <param name="TruthFound">Whether Wren has written what really happened under it.</param>
public sealed record NotebookPage(NotebookEntry Entry, bool TruthFound);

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
        entries.Where(e => flags.Has(e.Shows)).Select(e => new NotebookPage(e, flags.Has(e.Found))).ToList();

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
                entries.Add(new NotebookEntry(id, Text("title"), Paragraphs("gran"), Paragraphs("truth"), Text("shows"), Text("found")));
            }
        }
    }
}
