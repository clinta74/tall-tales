using Godot;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// La Chasse-galerie, the flying canoe: the snowy country slides down the screen far below, with the
/// canoe near the bottom in one of three lanes of sky and church steeples standing up into them.
/// Interact (or attack) paddles; left and right steer round the steeples. The sky lightens towards
/// dawn as the night goes. The game is paused underneath while it runs.
/// </summary>
public partial class FlightScreen : CanvasLayer
{
    const float LaneWidth = 110;
    const float SkyLeft = 320 - LaneWidth * 1.5f;
    const float CanoeY = 292;
    const string Hint = "Interact: paddle    Left / Right: steer round the steeples";

    Control root = null!;
    FlightView view = null!;
    Label banner = null!;
    Label hint = null!;
    ProgressBar way = null!;
    ProgressBar night = null!;

    CanoeFlight? flight;
    bool going;
    bool waitingToClose;
    TaskCompletionSource<bool>? done;

    public bool IsFlying => root.Visible;

    public override void _Ready()
    {
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always;
        root = new Control { Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        view = new FlightView { Screen = this };
        view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(view);

        banner = Outlined(Ui.Label("", 20, Ui.Accent), 5);
        banner.HorizontalAlignment = HorizontalAlignment.Center;
        banner.Position = new Vector2(0, 130);
        banner.Size = new Vector2(640, 40);
        root.AddChild(banner);

        hint = Outlined(Ui.Label(Hint, 10, new Color(Ui.Text, 0.85f)), 3);
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Position = new Vector2(0, 340);
        hint.Size = new Vector2(640, 16);
        root.AddChild(hint);

        foreach (var (text, y) in new[] { ("The coast", 6f), ("Dawn", 20f) })
        {
            var label = Outlined(Ui.Label(text, 9, Ui.Text), 3);
            label.Position = new Vector2(146, y);
            root.AddChild(label);
        }
        way = Bar(new Color("e8dcb0"), 10);
        night = Bar(new Color("e89048"), 24);
    }

    static Label Outlined(Label label, int size)
    {
        label.AddThemeConstantOverride("outline_size", size);
        label.AddThemeColorOverride("font_outline_color", new Color("10141e"));
        return label;
    }

    ProgressBar Bar(Color colour, float y)
    {
        var bar = new ProgressBar { ShowPercentage = false, Position = new Vector2(20, y), Size = new Vector2(120, 8), MaxValue = 1 };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = colour });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.45f) });
        root.AddChild(bar);
        return bar;
    }

    /// <summary>Flies it and reports whether the canoe got there before dawn, bargain kept.</summary>
    public async Task<bool> Run(FlightDef def)
    {
        flight = new CanoeFlight(def.Length, def.Dawn, def.Seed);
        going = waitingToClose = false;
        hint.Text = Hint;
        root.Modulate = Colors.Transparent;
        root.Visible = true;
        Controls.Lock(this);
        Sound.MenuClicks = false;
        GetTree().Paused = true;
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(root, "modulate:a", 1f, 0.5);
        await ToSignal(fadeIn, Tween.SignalName.Finished);

        foreach (var count in new[] { "Hold on to your hats...", "...and don't touch a steeple!" })
        {
            banner.Text = count;
            await ToSignal(GetTree().CreateTimer(1.1, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        }
        banner.Text = "PADDLE!";
        going = true;
        done = new TaskCompletionSource<bool>();
        var won = await done.Task;

        var fadeOut = CreateTween();
        fadeOut.TweenProperty(root, "modulate:a", 0f, 0.5);
        await ToSignal(fadeOut, Tween.SignalName.Finished);
        root.Visible = false;
        GetTree().Paused = false;
        Controls.Unlock(this);
        Sound.MenuClicks = true;
        return won;
    }

    public override void _Process(double delta)
    {
        if (!IsFlying || flight is null) return;
        var dt = (float)delta;
        view.Scroll += dt * (going ? flight.Speed : 30);
        if (going)
        {
            flight.Tick(dt);
            if (banner.Text == "PADDLE!" && flight.Distance > 200) banner.Text = "";
            if (flight.IsOver)
            {
                going = false;
                waitingToClose = true;
                if (flight.End == FlightEnd.Steeple) view.Shake = 0.5f;
                Sound.Play(flight.Won ? "levelup" : "crash");
                banner.Text = flight.End switch
                {
                    FlightEnd.Arrived => "There's the sea! Down before dawn!",
                    FlightEnd.Steeple => "A steeple! The bargain's broken!",
                    _ => "The sun's up! Down you come!",
                };
                hint.Text = "Press interact";
            }
        }
        if (!going && waitingToClose && flight.End != FlightEnd.Arrived) view.Fall += dt * 120;
        view.Shake = Math.Max(0, view.Shake - dt);
        way.Value = flight.Distance / flight.Length;
        night.Value = flight.Night;
        view.QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsFlying || flight is null) return;
        if (waitingToClose && (e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")))
        {
            waitingToClose = false;
            view.Fall = 0;
            done?.TrySetResult(flight.Won);
        }
        else if (!going) return;
        else if (e.IsActionPressed("interact") || e.IsActionPressed("attack") || e.IsActionPressed("ui_accept"))
        {
            flight.Paddle();
            Sound.Play("paddle", -4, 0.15f);
        }
        else if (e.IsActionPressed("move_left") || e.IsActionPressed("ui_left")) flight.Steer(-1);
        else if (e.IsActionPressed("move_right") || e.IsActionPressed("ui_right")) flight.Steer(1);
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Draws the night sky, the snowy country far below, the steeples and the canoe.</summary>
    partial class FlightView : Control
    {
        public FlightScreen Screen = null!;
        public float Scroll;
        public float Shake;
        /// <summary>How far the canoe has dropped, after a broken bargain or the sunrise.</summary>
        public float Fall;
        Texture2D? canoe, steeple, pine;
        readonly Random random = new();

        public override void _Draw()
        {
            canoe ??= Thing.Texture("flying_canoe");
            steeple ??= Thing.Texture("steeple");
            pine ??= FieldTileSet.ObjectTexture(Core.Maps.TileKind.Tree, 2);
            var flight = Screen.flight;
            if (flight is null) return;
            var jolt = Shake > 0 ? new Vector2(random.Next(-3, 4), random.Next(-2, 3)) : Vector2.Zero;

            // The sky, from deep night towards a red dawn.
            var dark = new Color("0c1430");
            var dawn = new Color("c06a5a");
            var sky = dark.Lerp(dawn, flight.Night * flight.Night);
            DrawRect(new Rect2(0, 0, 640, 360), sky);
            // Far below: snow, with the forest sliding past.
            DrawRect(new Rect2(0, 0, 640, 360), new Color(0.85f, 0.9f, 1f, 0.18f + 0.2f * flight.Night));
            for (var i = 0; i < 40; i++)
            {
                var y = (i * 53 + Scroll * 0.35f) % 400 - 30;
                var x = (i * 137) % 640;
                if (pine is not null) DrawTextureRect(pine, new Rect2(x, y, 24, 36), false, new Color(0.5f, 0.6f, 0.75f, 0.55f));
            }
            // Stars, fading as the sun comes.
            for (var i = 0; i < 50; i++)
            {
                var x = (i * 97) % 640;
                var y = (i * 61 + Scroll * 0.05f) % 360;
                DrawRect(new Rect2(x, y, 1, 1), new Color(1, 1, 0.9f, 0.9f * (1 - flight.Night)));
            }
            // The moon, setting.
            DrawCircle(new Vector2(560, 40 + 160 * flight.Night), 16, new Color(1f, 0.97f, 0.85f, 1 - flight.Night * 0.8f));
            // The lanes, faintly.
            for (var lane = 1; lane < CanoeFlight.Lanes; lane++)
                for (var y = Scroll % 40 - 40; y < 360; y += 40)
                    DrawRect(new Rect2(SkyLeft + lane * LaneWidth - 1, y, 2, 12), new Color(1, 1, 1, 0.08f));

            float ScreenY(float at) => CanoeY - (at - flight.Distance);
            float LaneX(int lane) => SkyLeft + LaneWidth * (lane + 0.5f);

            if (steeple is not null)
                foreach (var s in flight.Steeples)
                {
                    var y = ScreenY(s.At);
                    if (y < -80 || y > 440) continue;
                    DrawTextureRect(steeple, new Rect2(new Vector2(LaneX(s.Lane) - 32, y - 60) + jolt, new Vector2(64, 96)), false);
                }
            // The coast, coming up at the end.
            var coast = ScreenY(flight.Length);
            if (coast > -40) DrawRect(new Rect2(0, coast - 360, 640, 360), new Color("24466a"));

            if (canoe is not null)
            {
                var bob = Mathf.Sin(Scroll / 22) * 2;
                var at = new Vector2(LaneX(flight.Lane) - 48, CanoeY - 60 + bob + Fall) + jolt;
                DrawTextureRect(canoe, new Rect2(at, new Vector2(96, 96)), false, flight.End == FlightEnd.Steeple ? new Color(1, 0.7f, 0.7f) : Colors.White);
            }
        }
    }
}
