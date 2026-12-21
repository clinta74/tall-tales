using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Story;
using TallTales.Core.Techs;
using TallTales.Core.World;

namespace TallTales.Core;

/// <summary>Everything the game loads from its data folder, for checking against itself.</summary>
public sealed record GameContent
{
    public IReadOnlyCollection<MapLayout> Maps { get; init; } = [];
    public DialogueBook Dialogue { get; init; } = new();
    public CharacterBook Characters { get; init; } = new();
    public EnemyBook Enemies { get; init; } = new();
    public TechBook Techs { get; init; } = new();
    public QuestBook Quests { get; init; } = new();
    public LegendBook Legends { get; init; } = new();
    public ItemBook Items { get; init; } = new();
    public ShopBook Shops { get; init; } = new();
    public WorldAtlas World { get; init; } = new();
    public Notebook Notebook { get; init; } = new();
    public ActBook Acts { get; init; } = new();
    public SetPieceBook SetPieces { get; init; } = new();

    public Maps.DecorBook Decor { get; init; } = new();
    public TellingBook Tellings { get; init; } = new();

    /// <summary>Starting points for play-testing (game/data/checkpoints.json).</summary>
    public CheckpointBook Checkpoints { get; init; } = new();

    /// <summary>Who voices each line (game/data/voices.json).</summary>
    public VoiceCast Voices { get; init; } = new();

    /// <summary>
    /// Everything in a data folder (<c>game/data</c>), read from disk as the game reads it from its
    /// resources: for the tests and the tools, which run without Godot.
    /// </summary>
    public static GameContent LoadFolder(string data)
    {
        string Read(string name) => File.ReadAllText(Path.Combine(data, name));
        T Book<T>(string name, Action<T, string, string> load) where T : new()
        {
            var book = new T();
            load(book, Read(name), name);
            return book;
        }
        var dialogue = new DialogueBook();
        foreach (var file in Directory.GetFiles(Path.Combine(data, "dialogue"), "*.json").Order())
            dialogue.Load(File.ReadAllText(file), Path.GetFileName(file));
        return new GameContent
        {
            Maps = Directory.GetFiles(Path.Combine(data, "maps"), "*.json").Select(f => MapLayout.Parse(File.ReadAllText(f))).ToList(),
            Dialogue = dialogue,
            Characters = Book<CharacterBook>("characters.json", (b, t, n) => b.Load(t, n)),
            Enemies = Book<EnemyBook>("enemies.json", (b, t, n) => b.Load(t, n)),
            Techs = Book<TechBook>("techs.json", (b, t, n) => b.Load(t, n)),
            Quests = Book<QuestBook>("quests.json", (b, t, n) => b.Load(t, n)),
            Legends = Book<LegendBook>("legends.json", (b, t, n) => b.Load(t, n)),
            Items = Book<ItemBook>("items.json", (b, t, n) => b.Load(t, n)),
            Shops = Book<ShopBook>("shops.json", (b, t, n) => b.Load(t, n)),
            World = Book<WorldAtlas>("world.json", (b, t, n) => b.Load(t, n)),
            Notebook = Book<Notebook>("notebook.json", (b, t, n) => b.Load(t, n)),
            Acts = Book<ActBook>("acts.json", (b, t, n) => b.Load(t, n)),
            SetPieces = Book<SetPieceBook>("setpieces.json", (b, t, n) => b.Load(t, n)),
            Tellings = Book<TellingBook>("tellings.json", (b, t, n) => b.Load(t, n)),
            Checkpoints = Book<CheckpointBook>("checkpoints.json", (b, t, n) => b.Load(t, n)),
            Voices = Book<VoiceCast>("voices.json", (b, t, n) => b.Load(t, n)),
        };
    }
}
