using TallTales.Core.Party;
using TallTales.Core.Quests;

namespace TallTales.Core.Maps;

/// <param name="Dialogue">The conversation to show.</param>
/// <param name="Flag">The world flag that records this entity has been used.</param>
/// <param name="Joins">The character who joins the party once the conversation ends, if any.</param>
/// <param name="Rests">Whether the party rests here: everyone back on their feet at full HP and energy.</param>
public readonly record struct InteractionResult(string Dialogue, string Flag, string? Joins = null, bool Rests = false);

public static class EntityInteraction
{
    /// <summary>The flag set once an entity has been talked to, read or opened.</summary>
    public static string FlagFor(string mapId, MapEntity entity) =>
        $"{(entity.Kind == EntityKind.Chest ? "opened" : "talked")}:{mapId}/{entity.Id}";

    /// <summary>
    /// What happens when the leader uses an entity: its first conversation the first time, and its
    /// repeat conversation (if it has one) every time after. Setting the flag is left to the caller.
    /// </summary>
    public static InteractionResult Resolve(string mapId, MapEntity entity, WorldFlags flags, PartyRoster party)
    {
        var flag = FlagFor(mapId, entity);
        var dialogue = flags.Has(flag) && entity.Repeat is { } repeat ? repeat : entity.Dialogue;
        var joins = entity.Joins is { } id && !party.Has(id) ? id : null;
        return new InteractionResult(dialogue, flag, joins, Rests: entity.Kind == EntityKind.Camp);
    }

    /// <summary>Whether an entity is on its map: NPCs who have joined the party travel with it instead.</summary>
    public static bool IsPresent(MapEntity entity, PartyRoster party) => entity.Joins is null || !party.Has(entity.Joins);
}
