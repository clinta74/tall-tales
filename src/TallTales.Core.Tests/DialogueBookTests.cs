using TallTales.Core.Dialogue;

namespace TallTales.Core.Tests;

public class DialogueBookTests
{
    [Fact]
    public void Reads_speakers_and_narration()
    {
        var book = new DialogueBook();
        book.Load("""
            {
              "hello": [ { "speaker": "Hollis", "text": "Howdy." }, "He tips his hat." ]
            }
            """, "test.json");

        Assert.Equal([new DialogueLine("Hollis", "Howdy."), new DialogueLine(null, "He tips his hat.")], book["hello"]);
    }

    [Fact]
    public void Merges_files_and_rejects_a_repeated_id()
    {
        var book = new DialogueBook();
        book.Load("""{ "a": ["one"] }""", "a.json");
        book.Load("""{ "b": ["two"] }""", "b.json");

        Assert.True(book.Contains("a") && book.Contains("b"));
        var e = Assert.Throws<FormatException>(() => book.Load("""{ "a": ["again"] }""", "c.json"));
        Assert.Contains("c.json", e.Message);
    }

    [Theory]
    [InlineData("""["not", "an object"]""", "must be an object")]
    [InlineData("""{ "empty": [] }""", "non-empty list")]
    [InlineData("""{ "bad": [ { "speaker": "x" } ] }""", "needs to be a string")]
    [InlineData("""{ "bad": [ 42 ] }""", "needs to be a string")]
    [InlineData("{", "isn't valid JSON")]
    public void Rejects_broken_files(string json, string reason)
    {
        var e = Assert.Throws<FormatException>(() => new DialogueBook().Load(json, "f.json"));
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public void Unknown_id_names_itself()
    {
        var e = Assert.Throws<KeyNotFoundException>(() => new DialogueBook()["nobody"]);
        Assert.Contains("nobody", e.Message);
    }
}
