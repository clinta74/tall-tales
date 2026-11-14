namespace TallTales.Core.Combat;

public static class Damage
{
    /// <summary>
    /// A defender's defense while their armour is cracked (by Polly Ann's hammer, say): half what
    /// it was, rounded down, so everyone's hits land harder until it mends.
    /// </summary>
    public static int Cracked(int defense) => defense / 2;

    /// <summary>
    /// How much a hit takes off. An attacker as strong as the defender is tough deals the move's
    /// <paramref name="power"/>; twice as strong deals about a third more, half as strong about a
    /// third less. A little spread keeps numbers from repeating, and every hit does at least 1.
    /// </summary>
    /// <param name="roll">A random number in [0, 1): 0 is the low end of the spread, 1 the high end.</param>
    public static int Calculate(int power, int attack, int defense, double roll)
    {
        if (power <= 0) return 0;
        var scale = 2.0 * attack / Math.Max(1, attack + defense);
        var spread = 0.9 + 0.2 * Math.Clamp(roll, 0, 1);
        return Math.Max(1, (int)Math.Round(power * scale * spread));
    }
}
