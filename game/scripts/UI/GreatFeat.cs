using Godot;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// A legend's Great Feat, played over the screen while the fight waits. The legend strides in;
/// then either a stand of pines comes crashing down across the field and Babe stampedes through
/// ("timber"), a hammer comes down twice and the ground heaves ("quake"), an orchard springs up
/// round the party, healing and shielding them ("orchard"), or a flood comes down the field with a
/// keelboat riding it ("flood"), a storm brings lightning down on every enemy then smothers the
/// field in fog ("weather"), or a cyclone is dragged across the field with the legend riding it
/// ("cyclone"), molten steel pours across the field and is bent into a wall round the party ("pour"),
/// a tidal wave comes in off the sea with the Courser riding it ("wave"), or the lead tells their
/// own Tall Tale, a blow for each deed told tallest at the campfires ("tale"). Each blow hits every
/// enemy on screen.
/// </summary>
public partial class GreatFeat : CanvasLayer
{
    public bool IsPlaying { get; private set; }

    /// <summary>Heals the party on the field by the first amount and shields them for the second, in seconds.</summary>
    public Action<int, float>? Bless { get; set; }

    public override void _Ready()
    {
        Layer = 45;
        ProcessMode = ProcessModeEnum.Always;
    }

    /// <param name="targets">The enemies on screen, hit by each blow.</param>
    public async Task Play(LegendDef legend, IReadOnlyList<Enemy> targets)
    {
        if (IsPlaying) return;
        IsPlaying = true;
        Sound.Play("feat");
        Controls.Lock(this);
        GetTree().Paused = true;
        var screen = GetViewport().GetVisibleRect().Size;

        var root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var shade = new ColorRect { Color = new Color(0.05f, 0.04f, 0.1f, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(shade);

        var title = Ui.Label(Ui.Fill($"{legend.Name}:  {legend.Feat}"), 18, Ui.Accent);
        title.AddThemeConstantOverride("outline_size", 5);
        title.AddThemeColorOverride("font_outline_color", new Color("20160e"));
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Size = new Vector2(screen.X, 30);
        title.Position = new Vector2(0, 22);
        title.Modulate = Colors.Transparent;
        root.AddChild(title);

        // The legend, giant even by giant standards, facing right.
        var giant = Figure(legend.Look, 6, new Vector2(-110, screen.Y - 150));
        root.AddChild(giant);

        var stride = CreateTween().SetParallel();
        stride.TweenProperty(shade, "color:a", 0.55f, 0.3);
        stride.TweenProperty(title, "modulate:a", 1f, 0.3);
        stride.TweenProperty(giant, "position:x", 24f, 0.55).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        await ToSignal(stride, Tween.SignalName.Finished);
        await Pause(0.25);

        if (legend.Style is "quake" or "orchard" or "flood" or "weather" or "cyclone" or "pour" or "wave" or "tale")
        {
            await (legend.Style switch
            {
                "quake" => Quake(root, giant, screen, targets, legend),
                "orchard" => Orchard(root, giant, screen, targets, legend),
                "weather" => Storm(root, shade, giant, screen, targets, legend),
                "cyclone" => Cyclone(root, giant, screen, targets, legend),
                "pour" => Pour(root, giant, screen, targets, legend),
                "wave" => Flood(root, giant, screen, targets, legend, new Color(0.1f, 0.3f, 0.45f, 0.92f), new Color(0.92f, 0.97f, 1f), "courser", fromRight: true),
                "tale" => Tale(root, giant, screen, targets, legend),
                _ => Flood(root, giant, screen, targets, legend),
            });
            if (legend.Heal > 0 || legend.Shield > 0) Bless?.Invoke(legend.Heal, legend.Shield);
            if (legend.Blind > 0)
                foreach (var enemy in targets.Where(e => IsInstanceValid(e) && !e.IsDown)) enemy.Blind(legend.Blind);
            await Finish(root);
            return;
        }

        // The swing, then a row of pines topples across the field.
        var swing = CreateTween();
        swing.TweenProperty(giant, "rotation", 0.25f, 0.12);
        swing.TweenProperty(giant, "rotation", -0.1f, 0.1);
        swing.TweenProperty(giant, "rotation", 0f, 0.15);
        var trees = new List<TextureRect>();
        var random = new Random();
        for (var i = 0; i < 7; i++)
        {
            var tree = new TextureRect
            {
                // A pine or an oak (the objects atlas has them in that order after the first two oaks).
                Texture = FieldTileSet.ObjectTexture(TileKind.Tree, i % 2 == 0 ? 2 : 0),
                StretchMode = TextureRect.StretchModeEnum.Scale,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Size = new Vector2(64, 96),
                PivotOffset = new Vector2(32, 86),
                Position = new Vector2(140 + i * 66, 10 + random.Next(0, 70)),
            };
            root.AddChild(tree);
            trees.Add(tree);
        }
        var fall = CreateTween().SetParallel();
        for (var i = 0; i < trees.Count; i++)
            fall.TweenProperty(trees[i], "rotation", Mathf.Pi / 2.1f, 0.45).SetDelay(0.15 + i * 0.07).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
        await ToSignal(fall, Tween.SignalName.Finished);

        Blow(targets, legend.Power, legend.Attack);
        await Shake(root, 0.35);

        if (legend.FollowUp > 0 && legend.FollowUpLook is { } runner)
        {
            // Babe comes through at a gallop, straight across the field.
            var ox = Figure(runner, 5, new Vector2(-100, screen.Y - 135));
            root.AddChild(ox);
            var charge = CreateTween();
            charge.TweenProperty(ox, "position:x", screen.X + 20, 0.75).SetTrans(Tween.TransitionType.Linear);
            await Pause(0.35);
            Blow(targets, legend.FollowUp, legend.Attack);
            await Shake(root, 0.25);
            await ToSignal(charge, Tween.SignalName.Finished);
        }

        await Finish(root);
    }

    async Task Finish(Control root)
    {
        var fade = CreateTween();
        fade.TweenProperty(root, "modulate:a", 0f, 0.4);
        await ToSignal(fade, Tween.SignalName.Finished);
        root.QueueFree();
        GetTree().Paused = false;
        Controls.Unlock(this);
        IsPlaying = false;
    }

    /// <summary>Two hammer blows into the ground: the earth cracks open across the field and rocks fly.</summary>
    async Task Quake(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        var random = new Random();
        foreach (var (power, crackY) in new[] { (legend.Power, screen.Y - 70f), (legend.FollowUp, screen.Y - 110f) })
        {
            if (power <= 0) continue;
            var lift = CreateTween();
            lift.TweenProperty(giant, "rotation", -0.35f, 0.25).SetEase(Tween.EaseType.Out);
            lift.TweenProperty(giant, "rotation", 0.3f, 0.08).SetEase(Tween.EaseType.In);
            await ToSignal(lift, Tween.SignalName.Finished);

            // A crack racing out across the ground from the hammer.
            var crack = new Line2D { Width = 3, DefaultColor = new Color("2a1a0e"), Points = [new Vector2(110, crackY)] };
            root.AddChild(crack);
            var points = new List<Vector2> { new(110, crackY) };
            for (var x = 140f; x < screen.X + 20; x += 30) points.Add(new Vector2(x, crackY + random.Next(-10, 11)));
            var grow = CreateTween();
            grow.TweenMethod(Callable.From<float>(t =>
                crack.Points = points.Take(Math.Max(1, (int)(t * points.Count))).ToArray()), 0f, 1f, 0.3);

            // Rocks thrown up along the crack.
            for (var i = 0; i < 14; i++)
            {
                var chunk = new ColorRect { Color = new Color("7a6e60"), Size = new Vector2(6, 5), Position = new Vector2(120 + i * 36, crackY) };
                root.AddChild(chunk);
                var fly = CreateTween();
                var peak = crackY - random.Next(30, 90);
                fly.TweenProperty(chunk, "position:y", peak, 0.25).SetEase(Tween.EaseType.Out).SetDelay(i * 0.02);
                fly.TweenProperty(chunk, "position:y", crackY + 20, 0.3).SetEase(Tween.EaseType.In);
                fly.TweenProperty(chunk, "modulate:a", 0f, 0.15);
            }

            Blow(targets, power, legend.Attack);
            await Shake(root, 0.45);
            var settle = CreateTween();
            settle.TweenProperty(giant, "rotation", 0f, 0.15);
            await ToSignal(settle, Tween.SignalName.Finished);
        }
        await Pause(0.3);
    }

    /// <summary>Seeds flung in an arc, and a row of apple trees springing up out of the ground where they land.</summary>
    async Task Orchard(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        var random = new Random();
        var toss = CreateTween();
        toss.TweenProperty(giant, "rotation", -0.2f, 0.15);
        toss.TweenProperty(giant, "rotation", 0.15f, 0.1);
        toss.TweenProperty(giant, "rotation", 0f, 0.15);
        var spots = new List<Vector2>();
        for (var i = 0; i < 9; i++) spots.Add(new Vector2(150 + i * 54 + random.Next(-10, 10), screen.Y - 60 - random.Next(0, 90)));
        foreach (var (spot, i) in spots.Select((s, i) => (s, i)))
        {
            var seed = new ColorRect { Color = new Color("6a4428"), Size = new Vector2(4, 4), Position = new Vector2(120, screen.Y - 130) };
            root.AddChild(seed);
            var fly = CreateTween().SetParallel();
            fly.TweenProperty(seed, "position:x", spot.X, 0.45).SetDelay(i * 0.04);
            fly.Chain().TweenProperty(seed, "modulate:a", 0f, 0.05);
            var arc = CreateTween();
            arc.TweenProperty(seed, "position:y", spot.Y - 80, 0.22).SetEase(Tween.EaseType.Out).SetDelay(i * 0.04);
            arc.TweenProperty(seed, "position:y", spot.Y, 0.23).SetEase(Tween.EaseType.In);
        }
        await Pause(0.75);
        foreach (var (spot, i) in spots.OrderBy(s => s.Y).Select((s, i) => (s, i)))
        {
            var tree = new TextureRect
            {
                Texture = FieldTileSet.ObjectTexture(TileKind.AppleTree, i % 2),
                StretchMode = TextureRect.StretchModeEnum.Scale,
                TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Size = new Vector2(64, 96),
                PivotOffset = new Vector2(32, 84),
                Position = spot - new Vector2(32, 84),
                Scale = new Vector2(0.1f, 0.05f),
            };
            root.AddChild(tree);
            var grow = CreateTween();
            grow.TweenProperty(tree, "scale", Vector2.One, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out).SetDelay(i * 0.05);
        }
        await Pause(0.7);
        // Blossom drifting down over everything.
        for (var i = 0; i < 40; i++)
        {
            var petal = new ColorRect { Color = new Color(1f, 0.85f, 0.9f), Size = new Vector2(3, 3), Position = new Vector2(random.Next(0, (int)screen.X), -10) };
            root.AddChild(petal);
            var fall = CreateTween().SetParallel();
            fall.TweenProperty(petal, "position:y", screen.Y + 10, 1.2 + random.NextDouble()).SetDelay(random.NextDouble() * 0.5);
            fall.TweenProperty(petal, "position:x", petal.Position.X + random.Next(-40, 40), 1.4);
        }
        if (legend.Power > 0) Blow(targets, legend.Power, legend.Attack);
        await Pause(1.0);
    }

    /// <summary>A wall of river water sweeps the field left to right with a keelboat riding its crest, then drains back.</summary>
    async Task Flood(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend,
        Color? water = null, Color? foam = null, string? boatLook = null, bool fromRight = false, bool noBoat = false)
    {
        var sea = water ?? new Color(0.17f, 0.4f, 0.65f, 0.88f);
        var crest = foam ?? new Color(0.86f, 0.94f, 1f, 0.95f);
        // From the right, the whole wave is mirrored, and comes in from the other side.
        var wave = new Control { Position = new Vector2(fromRight ? screen.X * 2 : -screen.X, 0), Size = screen, Scale = new Vector2(fromRight ? -1 : 1, 1) };
        root.AddChild(wave);
        // The water: a rolling top edge that heaps up towards the front of the wave.
        var top = screen.Y * 0.45f;
        var edge = new List<Vector2>();
        for (var x = 0f; x <= screen.X; x += 8)
        {
            var heap = x / screen.X;
            edge.Add(new Vector2(x, top + 10 * Mathf.Sin(x / 22f) - 60 * heap * heap));
        }
        var body = new List<Vector2>(edge) { new(screen.X + 30, screen.Y * 0.2f), new(screen.X + 40, screen.Y), new(0, screen.Y) };
        wave.AddChild(new Polygon2D { Polygon = body.ToArray(), Color = sea });
        wave.AddChild(new Line2D { Points = edge.ToArray(), Width = 5, DefaultColor = crest });
        // Spray off the front.
        var spray = new List<Vector2>();
        for (var y = screen.Y * 0.2f; y < screen.Y; y += 14) spray.Add(new Vector2(screen.X + 30 + 10 * Mathf.Sin(y / 9f), y));
        wave.AddChild(new Line2D { Points = spray.ToArray(), Width = 7, DefaultColor = crest });
        var away = CreateTween();
        away.TweenProperty(giant, "modulate:a", 0f, 0.4);
        if (!noBoat && Thing.Texture(boatLook ?? legend.FollowUpLook ?? "keelboat_blue") is { } boat)
        {
            wave.AddChild(new TextureRect
            {
                Texture = boat, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
                Size = boat.GetSize() * 3, Position = new Vector2(screen.X - 280, top - 150), Rotation = -0.3f,
            });
        }
        var rush = CreateTween();
        rush.TweenProperty(wave, "position:x", fromRight ? screen.X - 40 : 40f, 0.7).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        await Pause(0.45);
        Blow(targets, legend.Power, legend.Attack);
        await Shake(root, 0.4);
        await ToSignal(rush, Tween.SignalName.Finished);
        var back = CreateTween();
        back.TweenProperty(wave, "position:x", fromRight ? screen.X * 2 : -screen.X, 0.8).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        await Pause(0.4);
        if (legend.FollowUp > 0)
        {
            Blow(targets, legend.FollowUp, legend.Attack);
            await Shake(root, 0.25);
        }
        await ToSignal(back, Tween.SignalName.Finished);
    }

    /// <summary>
    /// The legend tips a ladle and molten steel floods across the field; then, cooling, it's bent up
    /// into a row of bars round the party (the shield comes after, with the rest of the blessing).
    /// </summary>
    async Task Pour(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        var tip = CreateTween();
        tip.TweenProperty(giant, "rotation", 0.3f, 0.25);
        await Flood(root, giant, screen, targets, legend, new Color(1f, 0.45f, 0.1f, 0.92f), new Color(1f, 0.9f, 0.45f), noBoat: true);
        // The bars come up out of the ground in a row, glowing, and go grey as they cool.
        var bars = new List<ColorRect>();
        for (var i = 0; i < 14; i++)
        {
            var bar = new ColorRect
            {
                Color = new Color(1f, 0.6f, 0.2f), Size = new Vector2(10, 0), MouseFilter = Control.MouseFilterEnum.Ignore,
                Position = new Vector2(40 + i * (screen.X - 80) / 13f, screen.Y - 30),
            };
            root.AddChild(bar);
            bars.Add(bar);
        }
        var rise = CreateTween().SetParallel();
        for (var i = 0; i < bars.Count; i++)
        {
            var height = 90 + (i % 3) * 14;
            rise.TweenProperty(bars[i], "size:y", height, 0.25).SetDelay(i * 0.04);
            rise.TweenProperty(bars[i], "position:y", screen.Y - 30 - height, 0.25).SetDelay(i * 0.04);
            rise.TweenProperty(bars[i], "color", new Color(0.55f, 0.57f, 0.62f), 0.6).SetDelay(0.3 + i * 0.04);
        }
        await ToSignal(rise, Tween.SignalName.Finished);
        await Pause(0.4);
    }

    /// <summary>
    /// The lead tells their Tall Tale: each deed they told tallest at the campfires comes up in turn,
    /// told the way they told it, and lands a blow as hard as it was told tall.
    /// </summary>
    async Task Tale(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        var deeds = TallTale.Compose(GameData.Tellings, GameData.Flags);
        if (deeds.Count == 0)
        {
            Blow(targets, legend.Power, legend.Attack);
            await Shake(root, 0.3);
            return;
        }
        var caption = Ui.Label("", 13, Ui.Text);
        caption.AddThemeConstantOverride("outline_size", 4);
        caption.AddThemeColorOverride("font_outline_color", new Color("20160e"));
        caption.HorizontalAlignment = HorizontalAlignment.Center;
        caption.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        caption.Size = new Vector2(screen.X - 80, 40);
        caption.Position = new Vector2(40, 52);
        root.AddChild(caption);
        foreach (var (deed, level) in deeds)
        {
            caption.Text = Ui.Fill($"{deed.Name}: \"{deed.As(level)}\"");
            caption.Modulate = Colors.Transparent;
            // The deed itself rears up, bigger the taller it was told.
            var size = 3 + (int)level;
            var figure = Figure(deed.Look, size, new Vector2(screen.X + 20, screen.Y - 40 - 32 * size));
            figure.FlipH = true;
            root.AddChild(figure);
            var come = CreateTween().SetParallel();
            come.TweenProperty(caption, "modulate:a", 1f, 0.2);
            come.TweenProperty(figure, "position:x", screen.X - figure.Size.X - 20, 0.35).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
            await ToSignal(come, Tween.SignalName.Finished);
            var swing = CreateTween();
            swing.TweenProperty(giant, "rotation", 0.25f, 0.1);
            swing.TweenProperty(giant, "rotation", 0f, 0.15);
            Blow(targets, TallTale.Power(level, legend.Power), legend.Attack);
            await Shake(root, 0.2 + 0.08 * (int)level);
            var go = CreateTween().SetParallel();
            go.TweenProperty(figure, "modulate:a", 0f, 0.25);
            go.TweenProperty(caption, "modulate:a", 0f, 0.25).SetDelay(0.3);
            await ToSignal(go, Tween.SignalName.Finished);
            figure.QueueFree();
        }
    }

    /// <summary>
    /// Clouds roll in and it pours; lightning comes down on each enemy in turn, twice over; then a
    /// fog bank rolls across the whole field.
    /// </summary>
    async Task Storm(Control root, ColorRect shade, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        var random = new Random();
        var dark = CreateTween();
        dark.TweenProperty(shade, "color", new Color(0.04f, 0.05f, 0.1f, 0.72f), 0.4);
        // Rain: streaks falling across the screen the whole time.
        var rain = new Control { Size = screen };
        root.AddChild(rain);
        for (var i = 0; i < 70; i++)
        {
            var x = random.Next(-40, (int)screen.X);
            var drop = new Line2D { Points = [Vector2.Zero, new Vector2(-4, 14)], Width = 1, DefaultColor = new Color(0.72f, 0.82f, 1f, 0.7f) };
            drop.Position = new Vector2(x, random.Next(-200, 0));
            rain.AddChild(drop);
            var fall = CreateTween().SetLoops(6);
            fall.TweenProperty(drop, "position:y", screen.Y + 20, 0.4 + random.NextDouble() * 0.3).From((float)random.Next(-60, 0));
        }
        await Pause(0.45);

        foreach (var power in new[] { legend.Power, legend.FollowUp })
        {
            if (power <= 0) continue;
            var flash = new ColorRect { Color = new Color(1, 1, 0.9f, 0.85f), Size = screen, MouseFilter = Control.MouseFilterEnum.Ignore };
            root.AddChild(flash);
            foreach (var enemy in targets.Where(e => IsInstanceValid(e) && !e.IsDown))
                root.AddChild(Bolt(enemy.GetGlobalTransformWithCanvas().Origin + new Vector2(0, -10), random));
            var fade = CreateTween();
            fade.TweenProperty(flash, "color:a", 0f, 0.3);
            Blow(targets, power, legend.Attack);
            await Shake(root, 0.3);
            foreach (var bolt in root.GetChildren().OfType<Line2D>().ToList()) bolt.QueueFree();
            await Pause(0.35);
        }

        // Then the fog: a white bank rolls in over everything.
        var fog = new ColorRect { Color = new Color(0.9f, 0.92f, 0.95f, 0), Size = screen, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(fog);
        var away = CreateTween().SetParallel();
        away.TweenProperty(fog, "color:a", 0.85f, 0.6);
        away.TweenProperty(giant, "modulate:a", 0f, 0.6);
        await ToSignal(away, Tween.SignalName.Finished);
        await Pause(0.4);
    }

    /// <summary>A jagged bolt from the top of the screen down to a spot.</summary>
    static Line2D Bolt(Vector2 at, Random random)
    {
        var points = new List<Vector2>();
        for (var y = 0f; y < at.Y; y += 18) points.Add(new Vector2(at.X + random.Next(-10, 11), y));
        points.Add(at);
        return new Line2D { Points = points.ToArray(), Width = 3, DefaultColor = new Color(1, 0.96f, 0.6f) };
    }

    /// <summary>A twister crosses the field from left to right with the legend riding on top, hitting everything twice.</summary>
    async Task Cyclone(Control root, TextureRect giant, Vector2 screen, IReadOnlyList<Enemy> targets, LegendDef legend)
    {
        // The funnel: a stack of spinning grey rings, widest at the top.
        var twister = new Node2D { Position = new Vector2(-160, screen.Y - 30) };
        root.AddChild(twister);
        var rings = new List<Line2D>();
        for (var i = 0; i < 12; i++)
        {
            var width = 14 + i * i * 1.1f;
            var ring = new Line2D { Width = 6, DefaultColor = new Color(0.55f, 0.52f, 0.48f, 0.85f) };
            var points = new List<Vector2>();
            for (var a = 0; a <= 24; a++)
            {
                var angle = a * Mathf.Tau / 24;
                points.Add(new Vector2(Mathf.Cos(angle) * width, Mathf.Sin(angle) * width * 0.25f));
            }
            ring.Points = points.ToArray();
            ring.Position = new Vector2(0, -i * 14);
            twister.AddChild(ring);
            rings.Add(ring);
        }
        // The legend jumps on and rides it across.
        var ride = CreateTween().SetParallel();
        ride.TweenProperty(giant, "position", new Vector2(-60, screen.Y - 12 * 14 - 190), 0.4);
        await ToSignal(ride, Tween.SignalName.Finished);
        giant.Reparent(twister);
        giant.Position = new Vector2(-giant.Size.X / 2, -11 * 14 - giant.Size.Y + 30);

        var cross = CreateTween();
        cross.TweenProperty(twister, "position:x", screen.X + 200, 1.6).SetTrans(Tween.TransitionType.Sine);
        var hits = new[] { (0.55, legend.Power), (0.55, legend.FollowUp) };
        var spin = 0.0;
        var elapsed = 0.0;
        var next = 0;
        while (cross.IsRunning())
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var dt = GetProcessDeltaTime();
            elapsed += dt;
            spin += dt * 14;
            for (var i = 0; i < rings.Count; i++)
                rings[i].Position = new Vector2(Mathf.Sin((float)spin + i * 0.6f) * (4 + i), -i * 14);
            if (next < hits.Length && elapsed >= hits.Take(next + 1).Sum(h => h.Item1))
            {
                if (hits[next].Item2 > 0)
                {
                    Blow(targets, hits[next].Item2, legend.Attack);
                    _ = Shake(root, 0.25);
                }
                next++;
            }
        }
    }

    /// <summary>
    /// A character from their sheet, standing and facing right, blown up for the feat to
    /// <paramref name="scale"/> times their 16x32 frame on the field.
    /// </summary>
    static TextureRect Figure(string look, int scale, Vector2 at)
    {
        var sheet = GD.Load<Texture2D>(CharacterSprite.SheetPath(look));
        var frame = (Vector2)CharacterSprite.FrameSize(sheet);
        var size = frame * (CharacterSprite.WorldHeight * scale / frame.Y);
        return new TextureRect
        {
            Texture = CharacterSprite.Still(sheet, Facing.Right),
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Size = size,
            PivotOffset = new Vector2(size.X / 2, size.Y),
            Position = at - new Vector2((size.X - 16 * scale) / 2, 0),
        };
    }

    static void Blow(IReadOnlyList<Enemy> targets, int power, int attack)
    {
        foreach (var enemy in targets.Where(e => IsInstanceValid(e) && !e.IsDown))
            enemy.TakeHit(new Hit(power, attack, 160, enemy.GlobalPosition + new Vector2(0, -30)));
    }

    async Task Shake(Control root, double seconds)
    {
        var shake = CreateTween();
        var random = new Random();
        for (var t = 0.0; t < seconds; t += 0.04)
            shake.TweenProperty(root, "position", new Vector2(random.Next(-5, 6), random.Next(-4, 5)), 0.04);
        shake.TweenProperty(root, "position", Vector2.Zero, 0.04);
        await ToSignal(shake, Tween.SignalName.Finished);
    }

    SignalAwaiter Pause(double seconds) =>
        ToSignal(GetTree().CreateTimer(seconds, processAlways: true), SceneTreeTimer.SignalName.Timeout);
}
