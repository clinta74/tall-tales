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
}
