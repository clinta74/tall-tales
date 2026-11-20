using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// The weather drawn over the field: blowing dust, drifting fog, rain, or streaks of wind. It sits
/// above the map and below the HUD, and fades from one kind of weather to the next.
/// </summary>
public partial class WeatherLayer : CanvasLayer
{
    /// <summary>Where the weather comes from: the map the party is on.</summary>
    public Func<Weather> Source { get; set; } = () => Weather.Clear;

    sealed class Mote
    {
        public Vector2 At;
        public float Speed;
        public float Size;
        public float Phase;
    }

    readonly List<Mote> motes = new();
    readonly Random random = new();
    WeatherKind shown = WeatherKind.Clear;
    Vector2 wind;
    float strength;
    View view = null!;

    public override void _Ready()
    {
        Layer = 5;
        view = new View { Owner_ = this, MouseFilter = Control.MouseFilterEnum.Ignore };
        view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(view);
        for (var i = 0; i < 140; i++) motes.Add(new Mote());
        Scatter();
    }

    void Scatter()
    {
        var size = GetViewport().GetVisibleRect().Size;
        foreach (var m in motes)
        {
            m.At = new Vector2(random.NextSingle() * size.X, random.NextSingle() * size.Y);
            m.Speed = 0.7f + random.NextSingle() * 0.6f;
            m.Size = random.NextSingle();
            m.Phase = random.NextSingle() * Mathf.Tau;
        }
    }

    public override void _Process(double delta)
    {
        var dt = (float)delta;
        var weather = Source();
        // Fade out the old weather before the new one comes in.
        if (weather.Kind != shown)
        {
            strength = Mathf.MoveToward(strength, 0, dt / 0.8f);
            if (strength <= 0)
            {
                shown = weather.Kind;
                Scatter();
            }
        }
        else strength = Mathf.MoveToward(strength, shown == WeatherKind.Clear ? 0 : 1, dt / 1.2f);
        wind = new Vector2(weather.WindX, weather.WindY);
        if (strength <= 0 && shown == WeatherKind.Clear) { view.Visible = false; return; }
        view.Visible = true;

        var size = GetViewport().GetVisibleRect().Size;
        var blow = wind == Vector2.Zero ? Vector2.Zero : wind.Normalized();
        foreach (var m in motes)
        {
            var step = shown switch
            {
                WeatherKind.Dust => (blow == Vector2.Zero ? new Vector2(1, 0) : blow) * 260 + new Vector2(0, 20 * Mathf.Sin(m.Phase)),
                WeatherKind.Fog => new Vector2(10, 2) + wind * 0.4f,
                WeatherKind.Rain => new Vector2(60 + wind.X * 2, 380),
                WeatherKind.Wind => (blow == Vector2.Zero ? new Vector2(1, 0) : blow) * 340,
                // Flakes drift down, swaying.
                WeatherKind.Snow => new Vector2(14 * Mathf.Sin(m.Phase * 0.5f) + wind.X * 0.5f, 34),
                _ => Vector2.Zero,
            };
            m.Phase += dt * 3;
            m.At += step * m.Speed * dt;
            // Wrap round the screen, with a margin so big fog banks drift fully off before coming back.
            var margin = shown == WeatherKind.Fog ? 90 : 20;
            m.At = new Vector2(Wrap(m.At.X, -margin, size.X + margin), Wrap(m.At.Y, -margin, size.Y + margin));
        }
        view.QueueRedraw();
    }

    static float Wrap(float v, float min, float max) => v < min ? v + (max - min) : v > max ? v - (max - min) : v;

    partial class View : Control
    {
        public WeatherLayer Owner_ = null!;

        public override void _Draw()
        {
            var w = Owner_;
            var a = w.strength;
            var size = Size;
            switch (w.shown)
            {
                case WeatherKind.Dust:
                {
                    // A brown haze, rolling clouds of dust, and grit streaking past on the wind.
                    DrawRect(new Rect2(Vector2.Zero, size), new Color(0.8f, 0.6f, 0.36f, 0.34f * a));
                    var dir = w.wind == Vector2.Zero ? new Vector2(1, 0) : w.wind.Normalized();
                    for (var i = 0; i < 18; i++)
                    {
                        var m = w.motes[i];
                        var r = 40 + 50 * m.Size;
                        for (var k = 0; k < 4; k++)
                            DrawCircle(m.At, r * (1 - k * 0.2f), new Color(0.84f, 0.64f, 0.4f, 0.11f * a));
                    }
                    for (var i = 18; i < w.motes.Count; i++)
                    {
                        var m = w.motes[i];
                        var len = 10 + 16 * m.Size;
                        var grit = i % 3 == 0 ? new Color(0.36f, 0.24f, 0.14f, 0.6f * a) : new Color(0.98f, 0.9f, 0.74f, 0.75f * a);
                        DrawLine(m.At, m.At - dir * len, grit, 1);
                    }
                    break;
                }
                case WeatherKind.Fog:
                    DrawRect(new Rect2(Vector2.Zero, size), new Color(0.86f, 0.88f, 0.9f, 0.22f * a));
                    for (var i = 0; i < 24; i++)
                    {
                        var m = w.motes[i];
                        var r = 50 + 50 * m.Size;
                        for (var k = 0; k < 4; k++)
                            DrawCircle(m.At, r * (1 - k * 0.2f), new Color(0.92f, 0.94f, 0.96f, 0.07f * a));
                    }
                    break;
                case WeatherKind.Rain:
                    DrawRect(new Rect2(Vector2.Zero, size), new Color(0.14f, 0.18f, 0.3f, 0.24f * a));
                    foreach (var m in w.motes)
                    {
                        var drop = new Vector2(60 + w.wind.X * 2, 380).Normalized() * (10 + 8 * m.Size);
                        DrawLine(m.At, m.At - drop, new Color(0.8f, 0.88f, 1f, 0.8f * a), 1 + (m.Size > 0.6f ? 1 : 0));
                    }
                    break;
                case WeatherKind.Snow:
                    // A cold blue wash, and flakes: the near ones bigger and brighter.
                    DrawRect(new Rect2(Vector2.Zero, size), new Color(0.5f, 0.6f, 0.9f, 0.1f * a));
                    foreach (var m in w.motes)
                    {
                        var r = m.Size > 0.75f ? 1.6f : m.Size > 0.4f ? 1.1f : 0.7f;
                        DrawCircle(m.At, r, new Color(0.94f, 0.97f, 1f, (0.45f + 0.5f * m.Size) * a));
                    }
                    break;
                case WeatherKind.Wind:
                {
                    var dir = w.wind == Vector2.Zero ? new Vector2(1, 0) : w.wind.Normalized();
                    for (var i = 0; i < 40; i++)
                    {
                        var m = w.motes[i];
                        var len = 14 + 16 * m.Size;
                        var bend = new Vector2(-dir.Y, dir.X) * 2 * Mathf.Sin(m.Phase);
                        DrawPolyline([m.At - dir * len, m.At - dir * len / 2 + bend, m.At], new Color(1, 1, 1, 0.3f * a), 1);
                    }
                    break;
                }
            }
        }
    }
}
