using System.Text.Json;

namespace TallTales.Core.World;

/// <summary>
/// How the world map's picture is drawn: an equidistant conic projection, like the engraved maps
/// of North America around 1800, cropped to a frame. The art tool paints the map with these
/// settings and writes them beside the picture (<c>assets/worldmap/worldmap.json</c>), so markers
/// put by longitude and latitude land where the picture says they are.
/// </summary>
/// <param name="CentralMeridian">The longitude that runs straight up the middle, in degrees (west is negative).</param>
/// <param name="StandardParallel">The latitude drawn without distortion, in degrees.</param>
/// <param name="Left">The frame's left edge, in projected units.</param>
/// <param name="Top">The frame's top edge, in projected units (larger is further north).</param>
/// <param name="Right">The frame's right edge.</param>
/// <param name="Bottom">The frame's bottom edge.</param>
public sealed record MapProjection(double CentralMeridian, double StandardParallel, double Left, double Top, double Right, double Bottom)
{
    /// <summary>Projected units for a longitude and latitude, before the frame (x east, y north).</summary>
    public (double X, double Y) Raw(double longitude, double latitude)
    {
        var phi0 = Radians(StandardParallel);
        var n = Math.Sin(phi0);
        var g = Math.Cos(phi0) / n + phi0;
        var rho = g - Radians(latitude);
        var rho0 = g - phi0;
        var theta = n * Radians(longitude - CentralMeridian);
        return (rho * Math.Sin(theta), rho0 - rho * Math.Cos(theta));
    }

    /// <summary>Where a longitude and latitude fall on the picture, from 0 (left, top) to 1 (right, bottom).</summary>
    public (double X, double Y) Project(double longitude, double latitude)
    {
        var (x, y) = Raw(longitude, latitude);
        return ((x - Left) / (Right - Left), (Top - y) / (Top - Bottom));
    }

    static double Radians(double degrees) => degrees * Math.PI / 180;

    /// <summary>Reads the settings the art tool writes.</summary>
    public static MapProjection Parse(string json) =>
        JsonSerializer.Deserialize<MapProjection>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
        ?? throw new FormatException("The world map's projection is empty.");
}
