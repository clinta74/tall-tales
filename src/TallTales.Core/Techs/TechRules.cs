using TallTales.Core.Party;

namespace TallTales.Core.Techs;

/// <summary>Whether a tech can be used right now, and if not, why not.</summary>
public enum TechReadiness
{
    Ready,
    /// <summary>The user is knocked out.</summary>
    Down,
    CoolingDown,
    NotEnoughEnergy,
    /// <summary>A combo's partner isn't on the field, or is knocked out.</summary>
    NoPartner,
    PartnerTooFar,
    /// <summary>A combo's partner is short of energy.</summary>
    PartnerNotReady,
}

/// <summary>Energy, cooldowns and when a tech can be used.</summary>
public static class TechRules
{
    /// <summary>Energy back per second, always.</summary>
    public const float EnergyPerSecond = 1;

    /// <summary>Energy back each time a basic attack lands.</summary>
    public const int EnergyPerHit = 2;

    /// <summary>
    /// A heal grows with whoever's healing: an eighth more for every level past the first, so a
    /// Rally that was a third of your health at the start is still worth a turn at the end.
    /// </summary>
    public static int ScaledHeal(int power, int level) => (int)MathF.Round(power * (1 + 0.125f * (Math.Max(1, level) - 1)));

    public static TechReadiness Check(PartyMemberState user, TechDef tech)
    {
        if (user.IsKnockedOut) return TechReadiness.Down;
        if (user.CooldownLeft(tech.Id) > 0) return TechReadiness.CoolingDown;
        return user.Energy < tech.Cost ? TechReadiness.NotEnoughEnergy : TechReadiness.Ready;
    }

    /// <param name="distance">How far apart the user and partner stand.</param>
    public static TechReadiness CheckCombo(PartyMemberState user, PartyMemberState? partner, TechDef tech, float distance)
    {
        var own = Check(user, tech);
        if (own != TechReadiness.Ready) return own;
        if (partner is null || partner.IsKnockedOut) return TechReadiness.NoPartner;
        if (distance > tech.PartnerRange) return TechReadiness.PartnerTooFar;
        return partner.Energy < tech.Cost ? TechReadiness.PartnerNotReady : TechReadiness.Ready;
    }

    /// <summary>Takes the energy and starts the cooldown.</summary>
    public static void Spend(PartyMemberState user, TechDef tech)
    {
        user.Energy -= tech.Cost;
        user.StartCooldown(tech.Id, tech.Cooldown);
    }

    /// <summary>
    /// How fast to haul something a <paramref name="distance"/> away so it slides to a stop just short of
    /// the user, given how fast a push dies away (<paramref name="friction"/>, in pixels per second per second).
    /// </summary>
    /// <param name="stopShort">How far from the user it should come to rest.</param>
    public static float PullSpeed(float distance, float friction, float stopShort = 16) =>
        MathF.Sqrt(2 * friction * MathF.Max(0, distance - stopShort));

    /// <summary>
    /// Which of a tech's versions it's told as this time: any of them but the one told last.
    /// </summary>
    /// <param name="last">The version told last time, if any.</param>
    public static string Retell(TechDef tech, string? last, Random random)
    {
        if (tech.Versions.Count == 0) return tech.Id;
        var choices = tech.Versions.Where(v => v != last).ToList();
        return choices[random.Next(choices.Count)];
    }

    /// <summary>A short reason for the menu, or null when ready.</summary>
    public static string? Describe(TechReadiness readiness, float cooldownLeft, string? partnerName) => readiness switch
    {
        TechReadiness.Ready => null,
        TechReadiness.Down => "knocked out",
        TechReadiness.CoolingDown => $"ready in {MathF.Ceiling(cooldownLeft)}s",
        TechReadiness.NotEnoughEnergy => "not enough energy",
        TechReadiness.NoPartner => $"needs {partnerName ?? "a partner"}",
        TechReadiness.PartnerTooFar => $"{partnerName} too far",
        _ => $"{partnerName} short of energy",
    };
}
