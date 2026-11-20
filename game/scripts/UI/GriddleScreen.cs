using Godot;
using TallTales.Core.Movement;
using TallTales.Core.Story;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>
/// Greasing Paul's griddle (<see cref="GriddleRun"/>): the griddle seen from above, the lead
/// skating about it with bacon on their boots. The move keys push; the skater slides on. A few
/// seconds in, the batter comes down from the far end a row at a time. The game is paused
/// underneath while it runs.
/// </summary>
public partial class GriddleScreen : CanvasLayer
{
    const float Cell = 30;
    static readonly Vector2 Origin = new(320 - GriddleRun.Columns * Cell / 2, 74);
    const string Hint = "Move: skate (you slide!)   Grease the griddle before the batter lands";

    /// <summary>For scripted runs: the griddle skates itself (<see cref="GriddleRun.AutoPush"/>) and closes by itself.</summary>
    public static bool Autopilot { get; set; }

    Control root = null!;
    GriddleView view = null!;
    Label banner = null!;
    Label hint = null!;
    Label tally = null!;
    GriddleRun? run;
    Texture2D? skater;
    bool going;
    bool waitingToClose;
    TaskCompletionSource<bool>? done;

    public bool IsRunning => root.Visible;

    public override void _Ready()
    {
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always;
        root = new Control { Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        view = new GriddleView { Screen = this };
        view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(view);

        banner = Outlined(Ui.Label("", 22, Ui.Accent));
        banner.HorizontalAlignment = HorizontalAlignment.Center;
        banner.Position = new Vector2(0, 160);
        banner.Size = new Vector2(640, 40);
        root.AddChild(banner);

        hint = Outlined(Ui.Label(Hint, 10, new Color(Ui.Text, 0.85f)));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Position = new Vector2(0, 340);
        hint.Size = new Vector2(640, 16);
        root.AddChild(hint);

        var title = Outlined(Ui.Label("Sourdough Sam's griddle", 14, Ui.Text));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Position = new Vector2(0, 14);
        title.Size = new Vector2(640, 20);
        root.AddChild(title);

        tally = Outlined(Ui.Label("", 10, Ui.Text));
        tally.HorizontalAlignment = HorizontalAlignment.Center;
        tally.Position = new Vector2(0, 40);
        tally.Size = new Vector2(640, 16);
        root.AddChild(tally);
    }

    static Label Outlined(Label label)
    {
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeColorOverride("font_outline_color", new Color("10141e"));
        return label;
    }

    /// <summary>Runs the griddle with <paramref name="look"/> skating, and reports whether breakfast was saved.</summary>
    public async Task<bool> Run(GriddleDef def, string look)
    {
        run = new GriddleRun();
        skater = GD.Load<Texture2D>(CharacterSprite.SheetPath(look));
        going = waitingToClose = false;
        hint.Text = Hint;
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
        banner.Text = "SKATE!";
        going = true;
        done = new TaskCompletionSource<bool>();
        var won = await done.Task;
        DevTools.Log($"griddle: {(won ? "saved" : "stuck")}; {run.Flapjacks} flapjacks, {run.Stuck} stuck, greased {run.Greased:P0}");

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
        if (!IsRunning || run is null) return;
        if (going)
        {
            var push = Autopilot ? run.AutoPush() : ToCore(Input.GetVector("move_left", "move_right", "move_up", "move_down"));
            var rows = run.Batter;
            var stuck = run.Stuck;
            run.Tick((float)delta, push);
            if (run.Stuck > stuck) Sound.Play("hurt", -10, 0.2f);
            else if ((int)run.Batter > (int)rows) Sound.Play("item", -12, 0.2f);
            if (banner.Text == "SKATE!" && run.Clock > 1) banner.Text = "";
            if (banner.Text == "" && run.Batter > 0 && run.Batter < 0.4f) banner.Text = "Here comes the batter!";
            else if (banner.Text == "Here comes the batter!" && run.Batter >= 0.6f) banner.Text = "";
            if (run.IsOver)
            {
                going = false;
                waitingToClose = true;
                banner.Text = run.Won ? "Breakfast is saved!" : "It's all stuck to the griddle!";
                hint.Text = "Press interact";
                Sound.Play(run.Won ? "levelup" : "cancel");
                if (Autopilot) Run(CloseSoon());
            }
        }
        tally.Text = $"Greased {run.Greased:P0}    Flapjacks {run.Flapjacks}    Stuck {run.Stuck} (no more than {(int)(GriddleRun.Columns * GriddleRun.Rows * GriddleRun.Forgiven)})";
        view.QueueRedraw();
    }

    async Task CloseSoon()
    {
        await ToSignal(GetTree().CreateTimer(1.0, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        Close();
    }

    static async void Run(Task task) => await task;

    void Close()
    {
        if (!waitingToClose || run is null) return;
        waitingToClose = false;
        done?.TrySetResult(run.Won);
    }

    public override void _Input(InputEvent e)
    {
        if (!IsRunning || run is null) return;
        if (waitingToClose && (e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")))
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);

    /// <summary>Draws the cookhouse floor, the griddle, the grease, the batter and the skater.</summary>
    partial class GriddleView : Control
    {
        public GriddleScreen Screen = null!;

        public override void _Draw()
        {
            var run = Screen.run;
            if (run is null) return;
            var size = new Vector2(GriddleRun.Columns, GriddleRun.Rows) * Cell;

            // The cookhouse floor, then the griddle on its firebox.
            DrawRect(new Rect2(0, 0, 640, 360), new Color("5a3a20"));
            for (var y = 0; y < 360; y += 12) DrawRect(new Rect2(0, y, 640, 1), new Color("4a2e18"));
            DrawRect(new Rect2(Origin - new Vector2(10, 10), size + new Vector2(20, 20)), new Color("1a1614"));
            var glow = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 300f);
            DrawRect(new Rect2(Origin + new Vector2(-6, size.Y + 4), new Vector2(size.X + 12, 4)), new Color(1f, 0.45f, 0.1f, 0.4f + 0.3f * glow));
            for (var c = 0; c < GriddleRun.Columns; c++)
                for (var r = 0; r < GriddleRun.Rows; r++)
                {
                    var at = Origin + new Vector2(c, r) * Cell;
                    var greased = run.IsGreased(c, r);
                    DrawRect(new Rect2(at, new Vector2(Cell, Cell)), greased ? new Color("4c4a52") : new Color("2c2a2e"));
                    if (greased) DrawRect(new Rect2(at + new Vector2(4, 6 + (c + r) % 3 * 6), new Vector2(Cell - 12, 2)), new Color(1, 1, 1, 0.16f));
                    DrawRect(new Rect2(at, new Vector2(Cell, 1)), new Color(0, 0, 0, 0.25f));
                    if (!run.IsPoured(r)) continue;
                    var centre = at + new Vector2(Cell / 2, Cell / 2);
                    if (greased)
                    {
                        // A flapjack, golden.
                        DrawCircle(centre, Cell * 0.42f, new Color("b07a34"));
                        DrawCircle(centre, Cell * 0.36f, new Color("deaa58"));
                        DrawCircle(centre + new Vector2(-3, -3), Cell * 0.12f, new Color("f0cc80"));
                    }
                    else
                    {
                        // Stuck fast and burning.
                        DrawCircle(centre, Cell * 0.42f, new Color("3a2210"));
                        DrawCircle(centre + new Vector2(2, 1), Cell * 0.2f, new Color("1e120a"));
                        var puff = (float)((Time.GetTicksMsec() / 12 + (ulong)(c * 37)) % 40);
                        DrawCircle(centre - new Vector2(0, 6 + puff * 0.4f), 3 + puff * 0.08f, new Color(0.6f, 0.6f, 0.6f, 0.35f * (1 - puff / 40f)));
                    }
                }
            // The batter coming down: a pale wave along the row it's reaching.
            if (run.Batter > 0 && run.Batter < GriddleRun.Rows)
            {
                var y = Origin.Y + run.Batter * Cell;
                DrawRect(new Rect2(Origin.X, y - 6, size.X, 6), new Color("f2e2b4"));
                for (var x = 0; x < size.X; x += 10)
                    DrawCircle(new Vector2(Origin.X + x + 5, y), 4, new Color("f2e2b4"));
            }
            // The skater, a slab of bacon under each boot.
            var feet = Origin + new Vector2(run.Position.X, run.Position.Y) * Cell;
            DrawRect(new Rect2(feet + new Vector2(-9, -3), new Vector2(8, 5)), new Color("d06a5a"));
            DrawRect(new Rect2(feet + new Vector2(1, -3), new Vector2(8, 5)), new Color("d06a5a"));
            DrawRect(new Rect2(feet + new Vector2(-9, -2), new Vector2(8, 1)), new Color("f4d0c0"));
            DrawRect(new Rect2(feet + new Vector2(1, -2), new Vector2(8, 1)), new Color("f4d0c0"));
            if (Screen.skater is { } sheet)
            {
                var v = run.Velocity;
                var facing = v.LengthSquared() < 0.2f ? Core.Movement.Facing.Up : FacingRules.FromMovement(v.X, v.Y, Core.Movement.Facing.Up);
                var still = CharacterSprite.Still(sheet, facing);
                var frame = CharacterSprite.FrameSize(sheet);
                var drawn = new Vector2(frame.X, frame.Y) * 0.75f;
                DrawTextureRect(still, new Rect2(feet - new Vector2(drawn.X / 2, drawn.Y - 2), drawn), false);
            }
        }
    }
}
