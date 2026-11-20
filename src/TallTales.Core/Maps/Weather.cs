namespace TallTales.Core.Maps;

public enum WeatherKind
{
    Clear,
    /// <summary>A dust storm: the wind pushes everyone, and nobody sees far.</summary>
    Dust,
    /// <summary>Thick fog: enemies hardly see you until you're on top of them.</summary>
    Fog,
    /// <summary>Hard rain: everyone, party and enemy, moves slower.</summary>
    Rain,
    /// <summary>A strong wind that pushes everyone one way.</summary>
    Wind,
    /// <summary>Snow coming down: enemies see a little less far.</summary>
    Snow,
}

/// <summary>
/// The weather on the field: how it changes what the enemies see and how fast everyone moves.
/// </summary>
/// <param name="WindX">The wind's push across the map, in pixels per second (east is positive).</param>
/// <param name="WindY">The wind's push down the map, in pixels per second (south is positive).</param>
public readonly record struct Weather(WeatherKind Kind, float WindX = 0, float WindY = 0)
{
    public static readonly Weather Clear = new(WeatherKind.Clear);

    /// <summary>How far enemies see, as a share of how far they'd see on a clear day.</summary>
    public float SightScale => Kind switch
    {
        WeatherKind.Fog => 0.35f,
        WeatherKind.Dust => 0.6f,
        WeatherKind.Rain => 0.85f,
        WeatherKind.Snow => 0.8f,
        _ => 1,
    };

    /// <summary>How fast everyone moves under their own power, as a share of their usual speed.</summary>
    public float SpeedScale => Kind == WeatherKind.Rain ? 0.75f : 1;

    /// <summary>Whether it pushes anyone about.</summary>
    public bool Blows => WindX != 0 || WindY != 0;

    public static bool TryParse(string? text, out WeatherKind kind)
    {
        (var ok, kind) = text switch
        {
            "clear" => (true, WeatherKind.Clear),
            "dust" => (true, WeatherKind.Dust),
            "fog" => (true, WeatherKind.Fog),
            "rain" => (true, WeatherKind.Rain),
            "wind" => (true, WeatherKind.Wind),
            "snow" => (true, WeatherKind.Snow),
            _ => (false, WeatherKind.Clear),
        };
        return ok;
    }
}

/// <summary>
/// Weather over a map while a story flag holds: from <paramref name="Flag"/> being set (or from the
/// start, if that's null) until <paramref name="Until"/> is (or for good, if that's null).
/// </summary>
public sealed record MapWeather(string? Flag, string? Until, Weather Weather);
