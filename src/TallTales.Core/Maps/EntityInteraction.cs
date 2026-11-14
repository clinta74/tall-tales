using TallTales.Core.Party;
using TallTales.Core.Quests;

namespace TallTales.Core.Maps;

/// <param name="Dialogue">The conversation to show.</param>
/// <param name="Flag">The world flag that records this entity has been used.</param>
/// <param name="Joins">The character who joins the party once the conversation ends, if any.</param>
/// <param name="Rests">Whether the party rests here: everyone back on their feet at full HP and energy.</param>
/// <param name="Sets">Another flag to set when the conversation ends, from a <see cref="DialogueBranch"/> or the entity's first conversation.</param>
/// <param name="Gives">An item to hand over (a chest's contents, the first time).</param>
/// <param name="Shop">A shop to open once the conversation ends.</param>
/// <param name="SwingTo">Where the party swings across to, with no conversation at all (a lasso post, with Sue along).</param>
public readonly record struct InteractionResult(string Dialogue, string Flag, string? Joins = null, bool Rests = false, string? Sets = null,
    string? Gives = null, string? Shop = null, GridPoint? SwingTo = null);

public static class EntityInteraction
{
    /// <summary>The flag set once an entity has been talked to, read or opened.</summary>
    public static string FlagFor(string mapId, MapEntity entity) =>
        $"{(entity.Kind == EntityKind.Chest ? "opened" : "talked")}:{mapId}/{entity.Id}";

    /// <summary>
    /// What happens when the leader uses an entity: the first of its <see cref="MapEntity.When"/>
    /// conversations whose flag is set; otherwise its first conversation the first time and its
    /// repeat conversation (if it has one) after. Setting flags is left to the caller.
    /// </summary>
    public static InteractionResult Resolve(string mapId, MapEntity entity, WorldFlags flags, PartyRoster party)
    {
        var flag = FlagFor(mapId, entity);
        if (entity.Swing is { } landing && entity.SwingWith is { } roper && party.Has(roper))
            return new InteractionResult(entity.Dialogue, flag, SwingTo: landing);
        var joins = entity.Joins is { } id && !party.Has(id) && (entity.JoinsAfter is null || flags.Has(entity.JoinsAfter)) ? id : null;
        var rests = entity.Kind == EntityKind.Camp;
        var gives = flags.Has(flag) ? null : entity.Gives;
        if (entity.When.FirstOrDefault(w => flags.Has(w.Flag)) is { } branch)
            return new InteractionResult(branch.Dialogue, flag, joins, rests, branch.Sets, gives, entity.Shop);
        var first = !flags.Has(flag);
        var dialogue = !first && entity.Repeat is { } repeat ? repeat : entity.Dialogue;
        return new InteractionResult(dialogue, flag, joins, rests, first ? entity.Sets : null, gives, entity.Shop);
    }

    /// <summary>
    /// Whether an entity is on its map: not before its <see cref="MapEntity.ShowIf"/> flag is set,
    /// not once its <see cref="MapEntity.HiddenIf"/> flag is, and not an NPC who has joined the
    /// party (they travel with it instead).
    /// </summary>
    public static bool IsPresent(MapEntity entity, PartyRoster party, WorldFlags flags) =>
        (entity.Joins is null || !party.Has(entity.Joins)) && (entity.HiddenIf is null || !flags.Has(entity.HiddenIf))
        && (entity.ShowIf is null || flags.Has(entity.ShowIf));

    /// <summary>Whether an enemy is put on the map: not once it's been beaten for good.</summary>
    public static bool IsPresent(EnemySpawn enemy, WorldFlags flags) => enemy.Flag is null || !flags.Has(enemy.Flag);
}
