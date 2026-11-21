using TallTales.Core.Quests;

namespace TallTales.Core.Story;

/// <summary>
/// Flags a save made before part of the story was added can't have, but whose story it's already
/// past: a save from after Paul's axe came home never herded Babe or greased the griddle, because
/// those deeds weren't there yet. Setting them on load keeps such a save's quests where they were.
/// </summary>
public static class StoryUpgrades
{
    static readonly string[] JohnHenry =
        ["talked:big_bend_cut/john_henry", "steel_shaken", "john_to_camp", "night_falls", "drill_loose", "john_held_roof"];

    /// <summary>For each flag, what it means must already have happened.</summary>
    static readonly IReadOnlyDictionary<string, string[]> Past = new Dictionary<string, string[]>
    {
        // Paul's tale played out (Blue Snow Camp, the griddle, his first swing): see docs/legend-tales.md.
        ["paul_axe_returned"] = ["babe_home", "griddle_greased", "forty_cleared"],
        ["defeated:hodag"] = ["babe_home", "griddle_greased"],
        // John Henry's (the cut, the night the drill broke loose).
        ["talked:rail_camp/john_henry"] = JohnHenry,
        ["defeated:steam_drill"] = JohnHenry,
        ["john_henry_raced"] = JohnHenry,
        // The other legends' grounds, for a save that had already met them at home.
        ["seen:orchard"] = ["seen:seed_road", "planted_1", "planted_2", "planted_3", "seeds_planted", "wolf_freed", "wolf_gone", "seed_road_done", "seed_road_seen"],
        ["talked:the_landing/annie"] = ["seen:the_levee", "levee_held", "boat_hauled", "levee_seen"],
        ["seen:sod_house"] = ["seen:two_summers", "herd_1", "herd_2", "herd_3", "herd_in", "herd_seen"],
        ["talked:rio_grande_camp/sue"] = ["seen:coyote_draw", "howled", "coyotes_seen", "catfish_won"],
        ["talked:mill_town/joe"] = ["seen:mill_fair", "lift_done", "fair_seen"],
        ["talked:harbour/stormalong"] = ["seen:the_narrows", "soap_1", "soap_2", "soap_3", "hull_soaped", "hull_free", "kraken_beaten", "narrows_done"],
    };

    /// <summary>The flags these flags imply that aren't set yet.</summary>
    public static IEnumerable<string> Implied(WorldFlags flags) =>
        Past.Where(p => flags.Has(p.Key)).SelectMany(p => p.Value).Where(f => !flags.Has(f)).Distinct();
}
