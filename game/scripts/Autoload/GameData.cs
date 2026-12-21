using Godot;
using TallTales.Core;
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

namespace TallTales.Game;

/// <summary>
/// Loads everything in <c>res://data</c> at startup (maps, conversations, characters, enemies, techs,
/// quests, legends) and checks it all against itself, and holds the world flags and quest log for
/// the session. Problems are reported as errors at launch rather than when someone walks into them.
/// </summary>
public partial class GameData : Node
{
    const string MapsDir = "res://data/maps";
    const string DialogueDir = "res://data/dialogue";
    const string Data = "res://data";

    static readonly Dictionary<string, MapLayout> Maps = new();

    public static DialogueBook Dialogue { get; private set; } = new();
    public static CharacterBook Characters { get; private set; } = new();

    /// <summary>The lead's name as the data gives it, which the voices say. Once the player renames them, lines that name them aren't voiced.</summary>
    public static string RecordedLeadName { get; private set; } = "";
    public static EnemyBook Enemies { get; private set; } = new();
    public static TechBook Techs { get; private set; } = new();
    public static QuestBook Quests { get; private set; } = new();
    public static LegendBook Legends { get; private set; } = new();
    public static ItemBook Items { get; private set; } = new();
    public static ShopBook Shops { get; private set; } = new();
    public static WorldAtlas World { get; private set; } = new();
    public static Notebook Notebook { get; private set; } = new();
    public static ActBook Acts { get; private set; } = new();
    public static SetPieceBook SetPieces { get; private set; } = new();

    /// <summary>The decorations every map's sprinkled with (see <see cref="DecorBook"/>).</summary>
    public static DecorBook Decor { get; private set; } = new();
    public static TellingBook Tellings { get; private set; } = new();

    /// <summary>Starting points for play-testing (see <see cref="CheckpointBook"/>).</summary>
    public static CheckpointBook Checkpoints { get; private set; } = new();

    /// <summary>Everything loaded, together (for building a checkpoint).</summary>
    public static GameContent Content { get; private set; } = new();

    /// <summary>Speaker name → the look whose portrait shows beside their lines (game/data/portraits.json).</summary>
    public static Dictionary<string, string> Portraits { get; private set; } = new();

    /// <summary>What music plays where (game/data/music.json).</summary>
    public static MusicPlan Music { get; private set; } = new();
    public static WorldFlags Flags { get; private set; } = new();

    /// <summary>Where every quest stands, worked out from <see cref="Flags"/>.</summary>
    public static QuestLog QuestLog { get; private set; } = new(new QuestBook());

    public static MapLayout Map(string id) =>
        Maps.TryGetValue(id, out var map) ? map : throw new KeyNotFoundException($"No map called '{id}' in {MapsDir}.");

    public override void _EnterTree()
    {
        Maps.Clear();
        Dialogue = new DialogueBook();
        Flags = new WorldFlags();
        Characters = new CharacterBook();
        Enemies = new EnemyBook();
        Techs = new TechBook();
        Quests = new QuestBook();
        Legends = new LegendBook();
        Items = new ItemBook();
        Shops = new ShopBook();
        World = new WorldAtlas();
        Notebook = new Notebook();
        Acts = new ActBook();
        SetPieces = new SetPieceBook();
        Decor = new DecorBook();
        Tellings = new TellingBook();
        Checkpoints = new CheckpointBook();

        LoadFile("characters.json", Characters.Load);
        RecordedLeadName = Characters.Contains(CharacterBook.LeadId) ? Characters.Lead.Name : "";
        LoadFile("enemies.json", Enemies.Load);
        LoadFile("techs.json", Techs.Load);
        LoadFile("quests.json", Quests.Load);
        LoadFile("legends.json", Legends.Load);
        LoadFile("items.json", Items.Load);
        LoadFile("shops.json", Shops.Load);
        LoadFile("world.json", World.Load);
        LoadFile("notebook.json", Notebook.Load);
        LoadFile("acts.json", Acts.Load);
        LoadFile("setpieces.json", SetPieces.Load);
        LoadFile("decor.json", Decor.Load);
        LoadFile("tellings.json", Tellings.Load);
        LoadFile("checkpoints.json", Checkpoints.Load);
        LoadFile("music.json", (text, _) => Music = System.Text.Json.JsonSerializer.Deserialize<MusicPlan>(text,
            new System.Text.Json.JsonSerializerOptions { ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true,
                PropertyNameCaseInsensitive = true }) ?? new());
        LoadFile("portraits.json", (text, _) => Portraits = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(text,
            new System.Text.Json.JsonSerializerOptions { ReadCommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true }) ?? new());
        foreach (var (file, text) in ReadJson(DialogueDir))
            Report(file, () => Dialogue.Load(text, file));
        foreach (var (file, text) in ReadJson(MapsDir))
            Report(file, () =>
            {
                var map = MapLayout.Parse(text);
                Maps[map.Id] = map;
            });
        QuestLog = new QuestLog(Quests);

        var content = Content = new GameContent
        {
            Maps = Maps.Values, Dialogue = Dialogue, Characters = Characters, Enemies = Enemies,
            Techs = Techs, Quests = Quests, Legends = Legends, Items = Items, Shops = Shops, World = World, Notebook = Notebook, Acts = Acts, SetPieces = SetPieces, Tellings = Tellings, Decor = Decor,
            Checkpoints = Checkpoints,
        };
        foreach (var problem in WorldCheck.Problems(content))
            GD.PushError(problem);
        var looks = Maps.Values.SelectMany(m => m.Entities).Where(e => e.Kind != EntityKind.Thing).Select(e => e.Look).OfType<string>()
            .Concat(Characters.All.Select(c => c.Look)).Concat(Enemies.All.Select(e => e.Look)).Concat(Legends.All.Select(l => l.Look))
            .Concat(Tellings.All.Select(d => d.Look));
        foreach (var thing in Maps.Values.SelectMany(m => m.Entities).Where(e => e.Kind == EntityKind.Thing))
        {
            if (!Thing.Has(thing.Look!)) GD.PushError($"Entity '{thing.Id}' looks like '{thing.Look}', which isn't on the props sheet.");
        }
        foreach (var look in Portraits.Values.Distinct().Where(l => !ResourceLoader.Exists(PortraitPath(l))))
            GD.PushError($"No portrait for look '{look}' at {PortraitPath(look)}.");
        foreach (var look in looks.Distinct())
        {
            if (!ResourceLoader.Exists(CharacterSprite.SheetPath(look)))
                GD.PushError($"No character sheet for look '{look}' at {CharacterSprite.SheetPath(look)}.");
        }
    }

    /// <summary>What music plays where: see game/data/music.json.</summary>
    public sealed class MusicPlan
    {
        public string Title { get; set; } = "campfire";
        public string Default { get; set; } = "trail";
        public string Boss { get; set; } = "showdown";
        public Dictionary<string, string> Maps { get; set; } = new();
        public List<MusicAfter> After { get; set; } = new();

        /// <summary>The track for a map as things stand.</summary>
        public string For(string map) =>
            After.FirstOrDefault(a => a.Map == map && Flags.Has(a.Flag))?.Track ?? Maps.GetValueOrDefault(map) ?? Default;
    }

    public sealed record MusicAfter(string Flag, string Map, string Track);

    public static string PortraitPath(string look) => $"res://assets/portraits/{look}.png";

    /// <summary>Swaps in world flags from a save; the quest log takes them as its starting point.</summary>
    public static void ResetWorld(WorldFlags flags)
    {
        Flags = flags;
        QuestLog = new QuestLog(Quests);
        QuestLog.Update(Flags, quietly: true);
    }

    static void LoadFile(string name, Action<string, string> load) =>
        Report(name, () => load(Godot.FileAccess.GetFileAsString($"{Data}/{name}"), name));

    static void Report(string file, Action load)
    {
        try
        {
            load();
        }
        catch (Exception e) when (e is FormatException or MapFormatException)
        {
            GD.PushError($"{file}: {e.Message}");
        }
    }

    static IEnumerable<(string File, string Text)> ReadJson(string dir)
    {
        using var access = DirAccess.Open(dir);
        if (access is null)
        {
            GD.PushError($"Can't open {dir}: {DirAccess.GetOpenError()}");
            yield break;
        }
        foreach (var name in access.GetFiles().Where(f => f.EndsWith(".json")).Order())
            yield return (name, Godot.FileAccess.GetFileAsString($"{dir}/{name}"));
    }
}
