using Godot;
using TallTales.Core.Movement;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// Shaking steel for John Henry (<see cref="SteelDrive"/>), seen side on: John swinging at the
/// steel against the rock face, the lead kneeling to turn it. A ring closes on the steel's head as
/// each blow comes: press as it lands. In the race, the steam drill bores into the face below.
/// The game is paused underneath while it runs.
/// </summary>
public partial class SteelScreen : CanvasLayer
{
    const string Hint = "Interact (or attack) as the hammer lands: turn the steel";

    /// <summary>For scripted runs: the steel turns itself on every beat (<see cref="SteelDrive.AutoPress"/>) and closes by itself.</summary>
    public static bool Autopilot { get; set; }

    /// <summary>Pixels a foot of steel driven moves in the drawing.</summary>
    const float FootPx = 6;

    Control root = null!;
    SteelView view = null!;
    Label banner = null!;
    Label hint = null!;
    Label title = null!;
    Label tally = null!;
    SteelDrive? drive;
    Texture2D? john, shaker, drill;
    bool going;
    bool waitingToClose;
    SteelTurn shown;
    TaskCompletionSource<bool>? done;

    /// <summary>
    /// How each skin's dressed: who works beside you, what you're up against, and the words for it.
    /// "steel" is John Henry's, drawn as the rock face; the others share one simpler picture.
    /// </summary>
    sealed record Skin(string Legend, string Title, string Practice, string Hint, string Start, string Mine, string Rival, string Unit,
        string Good, string Miss, string Done, string Win, string Lose, Color Sky, Color Ground);

    static readonly Dictionary<string, Skin> Skins = new()
    {
        ["steel"] = new("john_henry", "John Henry against the steam drill", "Shaking steel for John Henry", Hint, "The whistle blows!",
            "John Henry", "Steam drill", "ft", "GOOD!", "BOUND! Set it right...", "That's steel-driving.", "{0} feet to {1}!", "The drill's ahead this time.",
            new Color("6a7a96"), new Color("5a4a3a")),
        ["bags"] = new("annie", "The levee's breaking!", "Passing sandbags", "Interact as each sandbag reaches you: pass it on", "Here comes the water!",
            "The levee", "The river", "ft", "PASSED!", "DROPPED! Pick it up...", "Done.", "The levee holds!", "The river's through. Again!",
            new Color("3a4458"), new Color("6a5a40")),
        ["lift"] = new("joe_magarac", "The strength contest", "The strength contest", "Interact on each heave: lift with the beat", "Heave!",
            "Lifted", "", "ft", "HEAVE!", "SLIPPED! Get a grip...", "Up over your head!", "", "",
            new Color("8a8478"), new Color("4a4440")),
        ["tug"] = new("stormalong", "The kraken's got the anchor!", "Hauling the anchor", "Interact on each heave: haul the chain", "HAUL!",
            "Your crew", "The kraken", "ft", "HAUL!", "IT SLIPPED! Grab it...", "Hauled!", "The kraken lets go!", "The kraken's got it back. Again!",
            new Color("2e4a6a"), new Color("6a5236")),
    };

    Skin skin = Skins["steel"];
    string skinName = "steel";

    public bool IsRunning => root.Visible;

    public override void _Ready()
    {
        Layer = 50;
        ProcessMode = ProcessModeEnum.Always;
        root = new Control { Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        view = new SteelView { Screen = this };
        view.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(view);

        title = Outlined(Ui.Label("", 14, Ui.Text));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Position = new Vector2(0, 14);
        title.Size = new Vector2(640, 20);
        root.AddChild(title);

        tally = Outlined(Ui.Label("", 10, Ui.Text));
        tally.HorizontalAlignment = HorizontalAlignment.Center;
        tally.Position = new Vector2(0, 40);
        tally.Size = new Vector2(640, 16);
        root.AddChild(tally);

        banner = Outlined(Ui.Label("", 22, Ui.Accent));
        banner.HorizontalAlignment = HorizontalAlignment.Center;
        banner.Position = new Vector2(0, 66);
        banner.Size = new Vector2(640, 40);
        root.AddChild(banner);

        hint = Outlined(Ui.Label(Hint, 10, new Color(Ui.Text, 0.85f)));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        hint.Position = new Vector2(0, 340);
        hint.Size = new Vector2(640, 16);
        root.AddChild(hint);
    }

    static Label Outlined(Label label)
    {
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeColorOverride("font_outline_color", new Color("10141e"));
        return label;
    }

    /// <summary>Runs practice or the race with <paramref name="look"/> shaking, and reports whether it was won.</summary>
    public async Task<bool> Run(SteelDef def, string look)
    {
        drive = new SteelDrive(def.Race);
        skinName = def.Skin;
        skin = Skins.GetValueOrDefault(def.Skin, Skins["steel"]);
        john = GD.Load<Texture2D>(CharacterSprite.SheetPath(skin.Legend));
        shaker = GD.Load<Texture2D>(CharacterSprite.SheetPath(look));
        drill = def.Race && skinName == "steel" ? GD.Load<Texture2D>(CharacterSprite.SheetPath("steam_drill")) : null;
        title.Text = def.Race ? skin.Title : skin.Practice;
        going = waitingToClose = false;
        shown = SteelTurn.None;
        hint.Text = skin.Hint;
        root.Modulate = Colors.Transparent;
        root.Visible = true;
        Controls.Lock(this);
        Sound.MenuClicks = false;
        GetTree().Paused = true;
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(root, "modulate:a", 1f, 0.4);
        await ToSignal(fadeIn, Tween.SignalName.Finished);

        banner.Text = def.Race ? skin.Start : skinName == "steel" ? "Watch the hammer..." : skin.Start;
        going = true;
        done = new TaskCompletionSource<bool>();
        var won = await done.Task;
        DevTools.Log($"steel: {(def.Race ? "race" : "practice")} {(won ? "won" : "lost")}; {drive.Depth:0.0} ft to the drill's {drive.DrillDepth:0.0}; good {drive.Good}, fair {drive.Fair}, missed {drive.Missed}");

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
        if (!IsRunning || drive is null) return;
        if (going)
        {
            if (Autopilot && drive.AutoPress()) drive.Press();
            var blows = drive.Blows;
            drive.Tick((float)delta);
            if (drive.Blows > blows)
            {
                shown = drive.Last;
                banner.Text = drive.Last switch
                {
                    SteelTurn.Good => skin.Good,
                    SteelTurn.Fair => "Fair",
                    _ => skin.Miss,
                };
                banner.Modulate = drive.Last == SteelTurn.Missed ? new Color(1, 0.6f, 0.5f) : Colors.White;
                Sound.Play(drive.Last == SteelTurn.Missed ? "block" : "hit", drive.Last == SteelTurn.Good ? -2 : -6, 0.1f);
            }
            else if (drive.Clock - drive.LastAt > 0.45f && drive.Blows > 0) banner.Text = "";
            if (drive.IsOver)
            {
                going = false;
                waitingToClose = true;
                banner.Modulate = Colors.White;
                banner.Text = !drive.IsRace ? skin.Done
                    : drive.Won ? string.Format(skin.Win, $"{drive.Depth:0}", $"{drive.DrillDepth:0}") : skin.Lose;
                hint.Text = "Press interact";
                Sound.Play(drive.Won ? "levelup" : "cancel");
                if (Autopilot) Run(CloseSoon());
            }
        }
        tally.Text = drive.IsRace
            ? $"{skin.Mine} {drive.Depth:0.0}    {skin.Rival} {drive.DrillDepth:0.0}    Beat {Math.Min(drive.Blows + 1, SteelDrive.RaceBlows)} of {SteelDrive.RaceBlows}"
            : $"{(skinName == "steel" ? "Driven" : skin.Mine)} {drive.Depth:0.0} of {SteelDrive.PracticeDepth:0} {skin.Unit}";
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
        if (!waitingToClose || drive is null) return;
        waitingToClose = false;
        done?.TrySetResult(drive.Won);
    }

    public override void _Input(InputEvent e)
    {
        if (!IsRunning || drive is null) return;
        var press = e.IsActionPressed("interact") || e.IsActionPressed("attack") || e.IsActionPressed("ui_accept");
        if (!press) return;
        if (waitingToClose) Close();
        else if (going) drive.Press();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Draws the rock face, the steel, John and his hammer, the shaker, the ring, and the drill.</summary>
    partial class SteelView : Control
    {
        public SteelScreen Screen = null!;

        const float FaceX = 420;

        public override void _Draw()
        {
            var drive = Screen.drive;
            if (drive is null) return;
            if (Screen.skinName != "steel")
            {
                Plain(drive, Screen.skin);
                return;
            }
            // Sky, ground, and the mountain's face.
            DrawRect(new Rect2(0, 0, 640, 360), new Color("6a7a96"));
            DrawRect(new Rect2(0, 250, 640, 110), new Color("5a4a3a"));
            DrawRect(new Rect2(FaceX, 0, 640 - FaceX, 360), new Color("4e4a46"));
            for (var i = 0; i < 9; i++)
                DrawRect(new Rect2(FaceX + 10 + i * 23 % 190, 20 + i * 37 % 300, 26, 3), new Color("3c3834"));
            DrawRect(new Rect2(FaceX - 3, 0, 3, 360), new Color("2e2a28"));

            Lane(drive, 190, drive.Depth, Screen.john, john: true);
            if (drive.IsRace) Lane(drive, 320, drive.DrillDepth, Screen.drill, john: false);
        }

        /// <summary>
        /// The other skins: the legend and the lead side by side, a ring closing over the lead's hands
        /// on each beat, and how it's going as two bars (or, for the contest, the bar going up).
        /// </summary>
        void Plain(SteelDrive drive, Skin skin)
        {
            DrawRect(new Rect2(0, 0, 640, 360), skin.Sky);
            DrawRect(new Rect2(0, 250, 640, 110), skin.Ground);
            if (Screen.skinName == "bags")
            {
                // The river, rising behind the levee as it gains.
                var water = 60 + 90 * Mathf.Clamp(drive.DrillDepth / 12f, 0, 1);
                DrawRect(new Rect2(0, 250 - water, 640, water), new Color("2e5a8a"));
                DrawRect(new Rect2(0, 250 - water, 640, 2), new Color("8cc0e4"));
                DrawRect(new Rect2(0, 236, 640, 14), new Color("7a6448"));
            }
            if (Screen.skinName == "tug")
            {
                // The chain running off over the side to something big in the water.
                DrawRect(new Rect2(470, 120, 170, 240), new Color("1e3a5a"));
                var pull = Mathf.Clamp((drive.Depth - drive.DrillDepth) * 6, -60, 60);
                DrawLine(new Vector2(330, 200), new Vector2(560 - pull, 230), new Color("8a8a90"), 4);
                for (var i = 0; i < 4; i++)
                    DrawLine(new Vector2(580 - pull + i * 12, 300), new Vector2(560 - pull + i * 6, 228 + i * 4), new Color("6a3a6a"), 6);
            }
            var feet = new Vector2(250, 250);
            if (Screen.john is { } legend)
            {
                var size = new Vector2(CharacterSprite.FrameSize(legend).X, CharacterSprite.FrameSize(legend).Y) * 1.6f;
                DrawTextureRect(CharacterSprite.Still(legend, Facing.Right), new Rect2(feet - new Vector2(size.X / 2 + 40, size.Y), size), false);
            }
            var hands = feet + new Vector2(40, -40);
            if (Screen.shaker is { } who)
            {
                var size = new Vector2(CharacterSprite.FrameSize(who).X, CharacterSprite.FrameSize(who).Y) * 1.2f;
                DrawTextureRect(CharacterSprite.Still(who, Facing.Right), new Rect2(feet + new Vector2(40 - size.X / 2, -size.Y), size), false);
            }
            if (Screen.skinName == "lift")
            {
                // The bar, going up as it's lifted.
                var up = Mathf.Clamp(drive.Depth / SteelDrive.PracticeDepth, 0, 1);
                var y = feet.Y - 30 - 60 * up;
                DrawRect(new Rect2(feet.X - 30, y, 140, 5), new Color("9aa2ae"));
                DrawCircle(new Vector2(feet.X - 30, y + 2), 12, new Color("3a3a40"));
                DrawCircle(new Vector2(feet.X + 110, y + 2), 12, new Color("3a3a40"));
                hands = new Vector2(feet.X + 40, y);
            }
            else if (Screen.skinName == "bags")
            {
                // The bag in the lead's arms as it's passed.
                DrawRect(new Rect2(hands - new Vector2(9, 6), new Vector2(18, 12)), new Color("c8a870"));
            }
            if (drive.IsRace)
            {
                Meter(new Vector2(160, 300), drive.Depth, new Color("80d080"), skin.Mine);
                Meter(new Vector2(160, 318), drive.DrillDepth, new Color("e06050"), skin.Rival);
            }
            if (drive.IsOver) return;
            var near = Mathf.Abs(drive.Clock - drive.NextBlow);
            var colour = drive.Bound ? new Color(1, 0.5f, 0.4f, 0.6f)
                : near <= SteelDrive.GoodWindow ? new Color("80ff90")
                : near <= SteelDrive.FairWindow ? new Color("ffe080") : new Color(1, 1, 1, 0.8f);
            DrawArc(hands, 10, 0, Mathf.Tau, 24, new Color(1, 1, 1, 0.35f), 2);
            if (!drive.Bound) DrawArc(hands, 10 + 46 * (1 - drive.Approach), 0, Mathf.Tau, 32, colour, 2);
            if (drive.Clock - drive.LastAt < 0.15f && drive.Last != SteelTurn.Missed)
                for (var i = 0; i < 6; i++)
                    DrawLine(hands, hands + Vector2.FromAngle(i * 1.05f + drive.Blows) * 14, new Color("ffd070"), 2);
        }

        void Meter(Vector2 at, float value, Color colour, string label)
        {
            DrawRect(new Rect2(at, new Vector2(320, 8)), new Color(0, 0, 0, 0.5f));
            DrawRect(new Rect2(at, new Vector2(320 * Mathf.Clamp(value / 16f, 0, 1), 8)), colour);
        }

        /// <summary>One bore into the face: the steel at <paramref name="y"/>, driven <paramref name="depth"/> feet.</summary>
        void Lane(SteelDrive drive, float y, float depth, Texture2D? sheet, bool john)
        {
            const float length = 130;
            var head = new Vector2(FaceX - length + depth * FootPx, y - 30);
            // The shaker, crouched behind the steel with both hands on it (drawn first, so the steel's in front).
            if (john && Screen.shaker is { } who)
            {
                var size = new Vector2(CharacterSprite.FrameSize(who).X, CharacterSprite.FrameSize(who).Y);
                DrawTextureRect(CharacterSprite.Still(who, Facing.Up), new Rect2(new Vector2(head.X + 22 - size.X / 2, y - size.Y + 8), size), false);
            }
            // The steel: a bar from its head into the rock.
            DrawRect(new Rect2(head.X, head.Y - 2, FaceX - head.X, 5), new Color("9aa2ae"));
            DrawRect(new Rect2(head.X, head.Y - 2, FaceX - head.X, 1), new Color("d8dee6"));
            DrawRect(new Rect2(head.X - 4, head.Y - 5, 6, 11), new Color("6a707a"));
            // Rock dust where it's bitten in.
            DrawCircle(new Vector2(FaceX + 4, head.Y), 4 + Mathf.Min(depth, 16) * 0.4f, new Color(0.8f, 0.76f, 0.7f, 0.25f));

            if (sheet is null) return;
            if (!john)
            {
                // The steam drill: it shudders as it bores.
                var shudder = (Time.GetTicksMsec() / 50 % 2 == 0) ? 1 : -1;
                var still = CharacterSprite.Still(sheet, Facing.Right);
                var frame = CharacterSprite.FrameSize(sheet);
                var size = new Vector2(frame.X, frame.Y) * 1.2f;
                DrawTextureRect(still, new Rect2(new Vector2(head.X - size.X + 6 + shudder, y - size.Y), size), false);
                DrawCircle(new Vector2(head.X - size.X / 2, y - size.Y - 6 - Time.GetTicksMsec() / 40 % 20), 6, new Color(1, 1, 1, 0.3f));
                return;
            }

            // John Henry, swinging: the hammer comes up through the beat and slams down as it lands.
            var johnSize = new Vector2(CharacterSprite.FrameSize(sheet).X, CharacterSprite.FrameSize(sheet).Y) * 1.5f;
            var feet = new Vector2(head.X - 70, y);
            DrawTextureRect(CharacterSprite.Still(sheet, Facing.Right), new Rect2(feet - new Vector2(johnSize.X / 2, johnSize.Y), johnSize), false);
            var shoulder = feet + new Vector2(6, -johnSize.Y * 0.7f);
            var since = drive.Clock - drive.LastAt;
            var swing = drive.Bound ? -1.6f
                : since < 0.12f ? 0.15f
                : Mathf.Lerp(-2.4f, 0.15f, Mathf.Pow(drive.Approach, 3));
            var reach = head - shoulder;
            var angle = reach.Angle() + swing;
            var tip = shoulder + Vector2.FromAngle(angle) * reach.Length();
            DrawLine(shoulder, tip, new Color("6a4a2a"), 3);
            DrawRect(new Rect2(tip - new Vector2(7, 5), new Vector2(14, 10)), new Color("3a3a40"));
            // Sparks as it lands.
            if (since < 0.15f && drive.Last != SteelTurn.Missed)
                for (var i = 0; i < 6; i++)
                    DrawLine(head, head + Vector2.FromAngle(i * 1.05f + drive.Blows) * (8 + 30 * since * 6), new Color("ffd070"), 2);

            // The ring closing on the steel's head as the blow comes.
            if (drive.IsOver) return;
            var near = Mathf.Abs(drive.Clock - drive.NextBlow);
            var colour = drive.Bound ? new Color(1, 0.5f, 0.4f, 0.6f)
                : near <= SteelDrive.GoodWindow ? new Color("80ff90")
                : near <= SteelDrive.FairWindow ? new Color("ffe080") : new Color(1, 1, 1, 0.8f);
            DrawArc(head, 10, 0, Mathf.Tau, 24, new Color(1, 1, 1, 0.35f), 2);
            if (!drive.Bound) DrawArc(head, 10 + 46 * (1 - drive.Approach), 0, Mathf.Tau, 32, colour, 2);
        }
    }
}
