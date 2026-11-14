using Godot;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// The keelboat race: the river runs up the screen in three lanes, the party's boat near the
/// bottom and the rival's wherever the race puts it. Interact (or attack) pushes on the pole;
/// left and right change lanes to miss the snags. The game is paused underneath while it runs.
/// </summary>
public partial class RaceScreen : CanvasLayer
{
    const float LaneWidth = 96;
    const float RiverLeft = 320 - LaneWidth * 1.5f;
    const float BoatY = 290;

    Control root = null!;
    RaceView view = null!;
    Label banner = null!;
    Label hint = null!;
    ProgressBar mine = null!;
    ProgressBar theirs = null!;

    KeelboatRace? race;
    RaceDef? def;
    bool going;
    bool waitingToClose;
    TaskCompletionSource<bool>? done;

    public bool IsRacing => root.Visible;

    public override void _Ready()
    {
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always;
        root = new Control { Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        view = new RaceView { Screen = this };
        view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(view);

        banner = Ui.Label("", 22, Ui.Accent);
        banner.AddThemeConstantOverride("outline_size", 5);
        banner.AddThemeColorOverride("font_outline_color", new Color("10141e"));
        banner.HorizontalAlignment = HorizontalAlignment.Center;
        banner.Position = new Vector2(0, 130);
        banner.Size = new Vector2(640, 40);
        root.AddChild(banner);

        hint = Ui.Label("Interact: pole    Left / Right: change lanes", 10, new Color(Ui.Text, 0.85f));
        hint.AddThemeConstantOverride("outline_size", 3);
        hint.AddThemeColorOverride("font_outline_color", new Color("10141e"));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Position = new Vector2(0, 340);
        hint.Size = new Vector2(640, 16);
        root.AddChild(hint);

        mine = Bar(new Color("3f6fb5"), 10);
        theirs = Bar(new Color("c83a2a"), 24);
    }

    ProgressBar Bar(Color colour, float y)
    {
        var bar = new ProgressBar { ShowPercentage = false, Position = new Vector2(20, y), Size = new Vector2(120, 8), MaxValue = 1 };
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = colour });
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.45f) });
        root.AddChild(bar);
        return bar;
    }

    /// <summary>Runs the race and reports whether the party won.</summary>
    public async Task<bool> Run(RaceDef race)
    {
        def = race;
        this.race = new KeelboatRace(race.Length, race.Seed);
        view.Rival = race.Rival;
        view.RivalLane = 1;
        going = waitingToClose = false;
        root.Modulate = Colors.Transparent;
        root.Visible = true;
        Controls.Lock(this);
        Sound.MenuClicks = false;
        GetTree().Paused = true;
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(root, "modulate:a", 1f, 0.4);
        await ToSignal(fadeIn, Tween.SignalName.Finished);

        foreach (var count in new[] { "3", "2", "1" })
        {
            banner.Text = count;
            await ToSignal(GetTree().CreateTimer(0.6, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        }
        banner.Text = "POLE!";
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
        if (!IsRacing || race is null) return;
        view.Scroll += (float)delta * (going ? race.Speed : 20);
        if (going)
        {
            var hits = race.SnagsHit;
            race.Tick((float)delta);
            if (race.SnagsHit > hits) { banner.Text = "SNAGGED!"; view.Shake = 0.3f; Sound.Play("crash", -4); }
            else if (banner.Text is "POLE!" or "SNAGGED!" && race.Stuck <= 0 && race.Distance > 120) banner.Text = "";
            // The rival slips round snags too.
            var ahead = race.Snags.FirstOrDefault(s => s.Lane == view.RivalLane && s.At > race.RivalDistance && s.At - race.RivalDistance < 70);
            if (ahead != default) view.RivalLane = view.RivalLane == 1 ? (ahead.At % 2 < 1 ? 0 : 2) : 1;
            if (race.IsOver)
            {
                going = false;
                waitingToClose = true;
                banner.Text = race.Won ? "You win the race!" : $"{def!.RivalName} wins!";
                hint.Text = "Press interact";
            }
        }
        view.Shake = Math.Max(0, view.Shake - (float)delta);
        mine.Value = race.Distance / race.Length;
        theirs.Value = race.RivalDistance / race.Length;
        view.QueueRedraw();
    }

    public override void _Input(InputEvent e)
    {
        if (!IsRacing || race is null) return;
        if (waitingToClose && (e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")))
        {
            waitingToClose = false;
            hint.Text = "Interact: pole    Left / Right: change lanes";
            done?.TrySetResult(race.Won);
        }
        else if (!going) return;
        else if (e.IsActionPressed("interact") || e.IsActionPressed("attack") || e.IsActionPressed("ui_accept"))
        {
            race.Pole();
            Sound.Play("paddle", -4, 0.15f);
        }
        else if (e.IsActionPressed("move_left") || e.IsActionPressed("ui_left")) race.Steer(-1);
        else if (e.IsActionPressed("move_right") || e.IsActionPressed("ui_right")) race.Steer(1);
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Draws the river, its banks, the snags and the boats.</summary>
    partial class RaceView : Control
    {
        public RaceScreen Screen = null!;
        public string Rival = "";
        public int RivalLane = 1;
        public float Scroll;
        public float Shake;
        Texture2D? mine, theirs, snag, pine;
        readonly Random random = new();

        public override void _Draw()
        {
            mine ??= Thing.Texture("keelboat_blue");
            theirs ??= Thing.Texture("keelboat_red");
            snag ??= Thing.Texture("snag");
            pine ??= FieldTileSet.ObjectTexture(Core.Maps.TileKind.Tree, 2);
            var race = Screen.race;
            if (race is null) return;
            var jolt = Shake > 0 ? new Vector2(random.Next(-3, 4), random.Next(-2, 3)) : Vector2.Zero;

            // Banks and water.
            DrawRect(new Rect2(0, 0, 640, 360), new Color("3d7a2c"));
            DrawRect(new Rect2(RiverLeft - 10, 0, LaneWidth * 3 + 20, 360), new Color("7a5c3c"));
            DrawRect(new Rect2(RiverLeft, 0, LaneWidth * 3, 360), new Color("2e68a6"));
            for (var i = 0; i < 26; i++)
            {
                var y = (i * 37 + Scroll * 1.0f) % 380 - 10;
                var x = RiverLeft + (i * 71 % (int)(LaneWidth * 3 - 20)) + 10;
                DrawRect(new Rect2(x, y, 14, 2), new Color("5a9ac4"));
            }
            for (var lane = 1; lane < 3; lane++)
                for (var y = (Scroll * 1.0f) % 40 - 40; y < 360; y += 40)
                    DrawRect(new Rect2(RiverLeft + lane * LaneWidth - 1, y, 2, 14), new Color(1, 1, 1, 0.12f));
            if (pine is not null)
                for (var i = 0; i < 12; i++)
                {
                    var y = (i * 64 + Scroll * 1.0f) % 768 - 120;
                    var left = i % 2 == 0;
                    var x = left ? 30 + (i * 23 % 70) : 470 + (i * 29 % 90);
                    DrawTextureRect(pine, new Rect2(x, y, 64, 96), false);
                }

            float ScreenY(float at) => BoatY - (at - race.Distance);
            float LaneX(int lane) => RiverLeft + LaneWidth * (lane + 0.5f);

            if (snag is not null)
                foreach (var s in race.Snags)
                {
                    var y = ScreenY(s.At);
                    if (y < -40 || y > 400) continue;
                    DrawTextureRect(snag, new Rect2(new Vector2(LaneX(s.Lane) - 32, y - 40) + jolt, new Vector2(64, 64)), false);
                }
            // The finish line.
            var finish = ScreenY(race.Length);
            if (finish > -10 && finish < 370)
                for (var x = 0; x < 12; x++)
                    DrawRect(new Rect2(RiverLeft + x * LaneWidth * 3 / 12, finish - 4, LaneWidth * 3 / 12, 8), x % 2 == 0 ? Colors.White : new Color("1a1210"));

            if (theirs is not null)
            {
                var y = ScreenY(race.RivalDistance);
                if (y > -100 && y < 420)
                    DrawTextureRect(theirs, new Rect2(LaneX(RivalLane) - 48, y - 60, 96, 96), false);
                // Off screen: a red marker at the edge, pointing the way to them.
                var red = new Color("c83a2a");
                var x = LaneX(RivalLane);
                if (y < -20)
                    DrawColoredPolygon([new Vector2(x, 4), new Vector2(x - 9, 18), new Vector2(x + 9, 18)], red);
                else if (y > 380)
                    DrawColoredPolygon([new Vector2(x, 356), new Vector2(x - 9, 342), new Vector2(x + 9, 342)], red);
            }
            if (mine is not null)
            {
                var bob = Mathf.Sin(Scroll / 18) * 1.5f;
                DrawTextureRect(mine, new Rect2(new Vector2(LaneX(race.Lane) - 48, BoatY - 60 + bob) + jolt, new Vector2(96, 96)), false,
                    race.Stuck > 0 ? new Color(1, 0.7f, 0.7f) : Colors.White);
            }
        }
    }
}
