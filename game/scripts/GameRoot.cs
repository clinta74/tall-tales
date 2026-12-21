using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Save;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// The main scene: owns the party, the camera and the UI layers, loads field maps and moves the
/// party between them, and turns what happens on the field (talking, joining, beating enemies,
/// opening chests, shopping, resting) into world flags, quest progress, XP, items, legends to call
/// on, and saves.
/// </summary>
public partial class GameRoot : Node
{
    const string StartMap = "tutorial_town";
    /// <summary>A new game arrives by the south road, the way the stage comes in.</summary>
    const string StartSpawn = "from_world";

    Node2D mapHost = null!;
    PartyController party = null!;
    ScreenFade fade = null!;
    AreaBanner banner = null!;
    DialogueBox dialogue = null!;
    GameOverScreen gameOver = null!;
    PartyCamera camera = null!;
    Notice notice = null!;
    GreatFeat feat = null!;
    ShopScreen shop = null!;
    WorldMapScreen worldMap = null!;
    readonly Lantern lantern = new() { Name = "Lantern" };
    SaveScreen saves = null!;
    ActCard actCard = null!;
    RaceScreen raceScreen = null!;
    GriddleScreen griddleScreen = null!;
    SteelScreen steelScreen = null!;
    TitleScreen title = null!;
    OptionsScreen options = null!;
    FlightScreen flightScreen = null!;
    BattleDirector battles = null!;

    /// <summary>The real party, put away while a flashback is played; null otherwise.</summary>
    (PartyRoster Roster, Inventory Pack, int Gauge)? present;
    NameScreen nameScreen = null!;
    readonly Random luck = new();

    /// <summary>Time spent playing (not paused), for save slots.</summary>
    double playSeconds;

    FieldMap? map;
    bool travelling;

    /// <summary>Where the party last arrived (a spawn, or a spot for a loaded game), which is where "Try again" starts from.</summary>
    (string Map, string? Spawn, Vector2 At, Facing Facing) checkpoint = (StartMap, StartSpawn, Vector2.Zero, Facing.Down);

    public override void _Ready()
    {
        mapHost = GetNode<Node2D>("MapHost");
        party = GetNode<PartyController>("Party");
        fade = GetNode<ScreenFade>("ScreenFade");
        banner = GetNode<AreaBanner>("AreaBanner");
        dialogue = GetNode<DialogueBox>("DialogueBox");
        gameOver = GetNode<GameOverScreen>("GameOverScreen");
        camera = GetNode<PartyCamera>("PartyCamera");
        notice = GetNode<Notice>("Notice");
        feat = GetNode<GreatFeat>("GreatFeat");
        shop = GetNode<ShopScreen>("ShopScreen");
        worldMap = GetNode<WorldMapScreen>("WorldMapScreen");
        saves = GetNode<SaveScreen>("SaveScreen");
        actCard = GetNode<ActCard>("ActCard");
        nameScreen = GetNode<NameScreen>("NameScreen");
        raceScreen = new RaceScreen { Name = "RaceScreen" };
        AddChild(raceScreen);
        griddleScreen = new GriddleScreen { Name = "GriddleScreen" };
        AddChild(griddleScreen);
        steelScreen = new SteelScreen { Name = "SteelScreen" };
        AddChild(steelScreen);
        flightScreen = new FlightScreen { Name = "FlightScreen" };
        AddChild(flightScreen);
        title = new TitleScreen { Name = "TitleScreen" };
        AddChild(title);
        options = new OptionsScreen { Name = "OptionsScreen" };
        AddChild(options);
        AddChild(new WeatherLayer { Name = "Weather", Source = () => map?.Weather ?? Weather.Clear });
        feat.Bless = (heal, shield) =>
        {
            foreach (var member in party.OnField.Where(m => !m.IsDown))
            {
                member.State.Hp += heal;
                member.Shield(shield);
                if (heal > 0) DamageNumber.Spawn(member.GetParent(), member.GlobalPosition + new Vector2(0, -22), $"+{heal}", new Color("90e070"));
            }
            party.NotifyChanged();
        };

        dialogue.PortraitFor = PortraitFor;
        party.Start(GameData.Characters.Lead, camera);
        lantern.Follow = () => party.Leader;
        GetNode<Node2D>("MapHost").AddSibling(lantern);
        party.Wiped += () =>
        {
            battles.Abort();
            Run(PartyWiped());
        };
        gameOver.Retry += () => Run(TryAgain());

        var hud = GetNode<PartyHud>("PartyHud");
        hud.Watch(party);
        hud.ShowGauge = () => KnownLegends().Any();
        GetNode<TacticsScreen>("TacticsScreen").Watch(party);
        var techBar = new TechBar { Name = "TechBar" };
        AddChild(techBar);
        techBar.Watch(party);
        var techs = GetNode<TechMenu>("TechMenu");
        techs.Watch(party);
        techs.Legends = KnownLegends;
        techs.Summon = legend => Run(Summon(legend));

        // The pack, for items, legends and the party's screens while walking about.
        var pack = new PackMenu { Name = "PackMenu" };
        AddChild(pack);
        pack.Watch(party);
        pack.Legends = KnownLegends;
        pack.Summon = legend => Run(Summon(legend));

        // Battles on the map, where they're being tried out.
        var battleMenu = new BattleMenu { Name = "BattleMenu" };
        AddChild(battleMenu);
        battles = new BattleDirector { Name = "Battles", Party = party, Camera = camera, Menu = battleMenu, Map = () => map };
        battles.Legends = KnownLegends;
        battles.Summon = Summon;
        battles.Changed += on => techBar.Visible = !on;
        AddChild(battles);
        GetNode<BossBar>("BossBar").Enemies = () => map?.Enemies ?? (IEnumerable<Enemy>)[];
        GetNode<BossBar>("BossBar").BattleOn = () => battles.IsActive;
        GetNode<PartyScreen>("PartyScreen").Watch(party);
        shop.Watch(party);
        var pause = GetNode<PauseMenu>("PauseMenu");
        pause.LoadGame = save => Run(LoadGame(save));
        pause.Options = back => options.Open(back);
        DevTools.Command += OnDevCommand;

        GameData.QuestLog.Update(GameData.Flags, quietly: true);
        Run(NewGame());
    }

    /// <summary>
    /// A new game: Tess's card for the first act, the player names the lead, and they arrive at the
    /// Crossroads. <c>--skip-intro</c> (for scripted runs) goes straight to the arrival.
    /// </summary>
    async Task NewGame()
    {
        if (await FromCheckpoint()) return;
        var skip = OS.GetCmdlineUserArgs().Contains("--skip-intro");
        if (!skip)
        {
            Sound.Music(GameData.Music.Title);
            while (true)
            {
                var latest = LatestSave();
                switch (await title.Ask(latest is not null))
                {
                    case TitleScreen.Choice.Continue:
                        await title.Leave();
                        await LoadGame(latest!);
                        return;
                    case TitleScreen.Choice.Load:
                        var picked = new TaskCompletionSource<SaveData?>();
                        saves.OpenToLoad(save => picked.TrySetResult(save), () => picked.TrySetResult(null));
                        if (await picked.Task is { } chosen)
                        {
                            await title.Leave();
                            await LoadGame(chosen);
                            return;
                        }
                        continue;
                    case TitleScreen.Choice.Options:
                        var back = new TaskCompletionSource();
                        options.Open(() => back.TrySetResult());
                        await back.Task;
                        continue;
                    case TitleScreen.Choice.Quit:
                        GetTree().Quit();
                        return;
                }
                break;
            }
            await title.Leave();
        }
        if (!skip && GameData.Acts.Opening is { } act) await actCard.Show(act);
        if (!skip) Rename(await nameScreen.Ask(GameData.Characters.Lead.Name));
        await Travel(StartMap, StartSpawn, Facing.Up, fadeOut: false);
    }

    /// <summary>
    /// For play-testing: <c>--checkpoint=id</c> (or just the id) starts a game at that point of the
    /// story (see game/data/checkpoints.json), with <c>--level=n</c> for another level than the
    /// checkpoint's and <c>--party=a,b</c> for who's on the field with the lead. <c>list</c> prints
    /// them all and quits.
    /// </summary>
    /// <returns>Whether a game was started (or the list printed).</returns>
    /// <summary>A checkpoint named on its own among the game's arguments (<c>play quill</c>), if one is.</summary>
    public static string? CheckpointArg => OS.GetCmdlineUserArgs().FirstOrDefault(a => !a.StartsWith('-'));

    async Task<bool> FromCheckpoint()
    {
        var args = OS.GetCmdlineUserArgs();
        string? Arg(string name) => args.FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];
        if ((Arg("checkpoint") ?? CheckpointArg) is not { Length: > 0 } id) return false;
        if (id == "list" || !GameData.Checkpoints.Contains(id))
        {
            if (id != "list") GD.PrintErr($"No checkpoint called '{id}'.");
            GD.Print("Checkpoints (play <id>, with --level=<n> or --party=<who>,<who> if you like):");
            foreach (var point in GameData.Checkpoints.All)
                GD.Print($"  {point.Id,-14} {point.Name} (level {GameData.Checkpoints.Kits.GetValueOrDefault(point.Kit)?.Level})");
            GetTree().Quit(id == "list" ? 0 : 1);
            return true;
        }
        var level = int.TryParse(Arg("level"), out var l) ? l : (int?)null;
        var field = Arg("party")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var at = GameData.Checkpoints[id];
        var save = GameData.Checkpoints.Build(at, GameData.Content, level, field);
        GD.Print($"Starting at checkpoint '{id}': {at.Name}; party {string.Join(", ", save.Members.Select(m => $"{m.Id} {m.Level}"))}.");
        await LoadGame(save, at.At.Spawn);
        return true;
    }

    /// <summary>The most recently saved game, if there is one.</summary>
    static SaveData? LatestSave() =>
        Enumerable.Range(0, SaveFiles.Slots + 1).Select(slot => SaveFiles.Read(slot).Save).OfType<SaveData>().MaxBy(s => s.SavedAt);

    void Rename(string name)
    {
        GameData.Characters.Rename(CharacterBook.LeadId, name);
        party.RenameLead(name);
    }

    /// <summary>
    /// A speaker's portrait: a party member of that name looks as they do now (young Ada in a
    /// flashback); anyone else as portraits.json says.
    /// </summary>
    Texture2D? PortraitFor(string speaker)
    {
        var name = Ui.Fill(speaker);
        var look = party.Roster.Roster.FirstOrDefault(m => m.Def.Name == name)?.Def.Look
                   ?? GameData.Portraits.GetValueOrDefault(speaker) ?? GameData.Portraits.GetValueOrDefault(name);
        return look is not null && ResourceLoader.Exists(GameData.PortraitPath(look)) ? GD.Load<Texture2D>(GameData.PortraitPath(look)) : null;
    }

    /// <summary>Opens a conversation; answers picked in it set their flags.</summary>
    void Say(IReadOnlyList<DialogueLine> lines, Action? then = null) =>
        dialogue.Open(lines, then, choice =>
        {
            if (choice.Sets is { } flag) SetFlag(flag);
        });

    public override void _ExitTree() => DevTools.Command -= OnDevCommand;

    public override void _Process(double delta)
    {
        if (!GetTree().Paused) playSeconds += delta;
        // A boss that's after the party has music of its own.
        if (map is not null && !actCard.IsShowing && !title.IsShowing)
        {
            var fighting = map.Enemies.Any(e => IsInstanceValid(e) && e.Def.Boss && !e.IsDown && e.Engaging);
            Sound.Music(fighting ? GameData.Music.Boss : GameData.Music.For(map.Layout.Id));
        }
    }

    /// <summary>Moves the party to a map, at a spawn point or (for a loaded game) at a spot.</summary>
    async Task Travel(string mapId, string? spawn, Facing facing, bool fadeOut = true, Vector2? at = null)
    {
        if (travelling) return;
        travelling = true;
        Controls.Lock(this);
        try
        {
            if (fadeOut)
            {
                Sound.Play("door");
                await fade.Out();
            }
            LoadMap(GameData.Map(mapId), spawn, facing, at);
            await fade.In();
        }
        finally
        {
            Controls.Unlock(this);
            travelling = false;
        }
        PlayArrivalScene();
    }

    /// <summary>Plays the first of the map's arrival scenes that's due, once.</summary>
    void PlayArrivalScene()
    {
        if (map is null) return;
        var scene = map.Layout.Scenes.FirstOrDefault(sc => !GameData.Flags.Has(sc.Flag) && (sc.After is null || GameData.Flags.Has(sc.After)));
        if (scene is null) return;
        Say(GameData.Dialogue[scene.Dialogue], () => SetFlag(scene.Flag));
    }

    /// <summary>Waits until no conversation is open and the party isn't between maps.</summary>
    async Task Settle()
    {
        while (dialogue.IsOpen || travelling || actCard.IsShowing) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    /// <summary>
    /// A flashback: the real party is put away and the story is played as the flashback's party,
    /// at the same level as the lead, on the flashback's map.
    /// </summary>
    async Task BeginFlashback(FlashbackDef flashback)
    {
        await Settle();
        var level = party.Roster.Roster.Max(m => m.Level);
        present = (party.Roster, party.Pack, party.Gauge.Value);
        var young = new PartyRoster(GameData.Characters[flashback.Party[0]]);
        young.Roster[0].CatchUp(level);
        foreach (var id in flashback.Party.Skip(1)) young.Join(GameData.Characters[id]);
        var pack = new Inventory();
        pack.Add("tonic", 3);
        await fade.Out();
        party.Load(young, pack, 0);
        await Travel(flashback.To.Map, flashback.To.Spawn, Facing.Up, fadeOut: false);
    }

    /// <summary>Back to the present: the real party as it was, where the flashback began.</summary>
    async Task EndFlashback(FlashbackDef flashback)
    {
        await Settle();
        if (present is not { } was) return;
        present = null;
        await fade.Out();
        party.Load(was.Roster, was.Pack, was.Gauge);
        await Travel(flashback.Back.Map, flashback.Back.Spawn, Facing.Down, fadeOut: false);
    }

    /// <summary>A race: win and the party goes on to the finish; either way it can be run again from the start flag.</summary>
    async Task Race(RaceDef race)
    {
        await Settle();
        var won = await raceScreen.Run(race);
        GameData.Flags.Clear(race.On);
        SetFlag(won ? race.Won : race.Lost);
        if (won) await Travel(race.To.Map, race.To.Spawn, Facing.Up);
    }

    /// <summary>The flying canoe: land at the far end before dawn and the party's there; otherwise it can be flown again.</summary>
    async Task Fly(FlightDef flight)
    {
        await Settle();
        var won = await flightScreen.Run(flight);
        GameData.Flags.Clear(flight.On);
        SetFlag(won ? flight.Won : flight.Lost);
        if (won) await Travel(flight.To.Map, flight.To.Spawn, Facing.Right);
    }

    /// <summary>Set pieces under way (or about to be, once the conversation that started them closes).</summary>
    int piecesUnderWay;

    async Task Piece(Task piece)
    {
        piecesUnderWay++;
        try { await piece; }
        finally { piecesUnderWay--; }
    }

    /// <summary>Paul's griddle: breakfast saved or not, it can be tried again from the start flag.</summary>
    async Task Griddle(GriddleDef griddle)
    {
        await Settle();
        var won = await griddleScreen.Run(griddle, party.Leader.State.Def.Look);
        GameData.Flags.Clear(griddle.On);
        SetFlag(won ? griddle.Won : griddle.Lost);
    }

    /// <summary>Shaking steel for John Henry: practice, or the race (lose it and it can be run again from the start flag).</summary>
    async Task Steel(SteelDef steel)
    {
        await Settle();
        var won = await steelScreen.Run(steel, party.Leader.State.Def.Look);
        GameData.Flags.Clear(steel.On);
        if (won) SetFlag(steel.Won);
        else if (steel.Lost is { } lost) SetFlag(lost);
    }

    /// <summary>
    /// A scene played out on the map (a legend's deed), the party held still to watch. Steps that
    /// name someone who isn't on the map are skipped.
    /// </summary>
    async Task Show(ShowDef show)
    {
        await Settle();
        DevTools.Log($"scene: {show.Id}");
        Controls.Lock(this);
        var following = camera.Target;
        var look = new Node2D { Name = "SceneLook" };
        try
        {
            foreach (var step in show.Steps)
            {
                if (map is null) break;
                await ShowStep(step, look, following);
            }
        }
        finally
        {
            camera.Target = following;
            if (IsInstanceValid(look)) look.QueueFree();
            Controls.Unlock(this);
        }
        if (show.Done is { } done) SetFlag(done);
    }

    async Task ShowStep(ShowStep step, Node2D look, Node2D? following)
    {
        Node2D? Actor() => step.Actor == "lead" ? party.Leader : map!.Entity(step.Actor!);
        Vector2 Spot(GridPoint p) => FieldMap.StandingSpot(p);
        switch (step.Kind)
        {
            case ShowStepKind.Walk when Actor() is Npc npc:
            {
                var to = Spot(step.At!.Value);
                const float speed = 70;
                while (IsInstanceValid(npc) && npc.GlobalPosition.DistanceTo(to) > 1.5f)
                {
                    var dt = (float)GetPhysicsProcessDeltaTime();
                    var way = (to - npc.GlobalPosition).LimitLength(speed * dt);
                    npc.GlobalPosition += way;
                    npc.Stride(way / dt);
                    await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
                }
                if (IsInstanceValid(npc)) npc.Stride(Vector2.Zero);
                break;
            }
            case ShowStepKind.Face when Actor() is { } who:
            {
                var toward = Spot(step.At!.Value) - who.GlobalPosition;
                if (who is Npc npc) npc.Face(toward);
                else if (who is PartyMember member) member.Aim(Spot(step.At!.Value));
                break;
            }
            case ShowStepKind.Act when Actor() is Npc npc:
                npc.Swing(0.5);
                Sound.Play("swing");
                await Wait(0.3);
                break;
            case ShowStepKind.Say:
            {
                var said = new TaskCompletionSource();
                Say(GameData.Dialogue[step.Name!], () => said.TrySetResult());
                await said.Task;
                break;
            }
            case ShowStepKind.Set:
                SetFlag(step.Name!);
                break;
            case ShowStepKind.Wait:
                await Wait(step.Seconds);
                break;
            case ShowStepKind.Sound:
                Sound.Play(step.Name!);
                break;
            case ShowStepKind.Shake:
            {
                var shake = camera.CreateTween();
                for (var t = 0.0; t < step.Seconds; t += 0.04)
                    shake.TweenProperty(camera, "offset", new Vector2(luck.Next(-4, 5), luck.Next(-3, 4)), 0.04);
                shake.TweenProperty(camera, "offset", Vector2.Zero, 0.04);
                break;
            }
            case ShowStepKind.Sweep:
                TechFlash.Ring(map!.Actors, Spot(step.At!.Value), step.Radius, heal: false, 0.6);
                break;
            case ShowStepKind.Look when step.At is { } at:
                if (look.GetParent() is null) map!.AddChild(look);
                look.GlobalPosition = Spot(at);
                camera.Target = look;
                await Wait(0.6);
                break;
            case ShowStepKind.Look:
                camera.Target = following;
                await Wait(0.4);
                break;
        }
    }

    async Task Wait(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    /// <summary>The story carries the party on to somewhere else.</summary>
    async Task Carry(TravelDef travel)
    {
        await Settle();
        await Travel(travel.To.Map, travel.To.Spawn, Facing.Up);
    }

    /// <summary>Shows an act's card once nothing else is on screen.</summary>
    async Task OpenAct(ActDef act)
    {
        while (dialogue.IsOpen || travelling) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Sound.Music(GameData.Music.Title);
        await actCard.Show(act);
        if (map is not null) Sound.Music(GameData.Music.For(map.Layout.Id));
    }

    void LoadMap(MapLayout layout, string? spawn, Facing facing, Vector2? at = null)
    {
        battles.Abort();
        party.LeaveMap();
        if (map is not null)
        {
            mapHost.RemoveChild(map);
            map.QueueFree();
        }

        map = new FieldMap();
        map.Build(layout, GameData.Flags, party.Roster, GameData.Enemies);
        foreach (var enemy in map.Enemies) Wire(enemy);
        var enemies = map.Enemies;
        party.Enemies = () => enemies.Where(e => IsInstanceValid(e));
        map.ExitReached += exit =>
        {
            // Nobody leaves in the middle of a battle (except by running).
            if (battles.IsActive) return;
            if (exit.ToWorld) OpenWorldMap(exit, layout);
            else Run(Travel(exit.ToMap, exit.ToSpawn, FacingFrom(exit, layout)));
        };
        map.EntityInteracted += OnEntityInteracted;
        // Animals that can be driven shy from the leader (not in a battle), and arriving sets their flag.
        map.Herder = () => battles.IsActive || party.Leader.IsDown ? null : party.Leader.GlobalPosition;
        map.Herded += herd => SetFlag(herd.Sets);
        map.DoorTried += () =>
        {
            // A knock, and one of the ways a shut door says no.
            Sound.Play("knock");
            var lines = GameData.Dialogue["door_shut"];
            Say([lines[luck.Next(lines.Count)]]);
        };
        mapHost.AddChild(map);

        var arrival = at ?? map.SpawnPosition(spawn!);
        party.Arrive(map.Actors, arrival, facing);
        checkpoint = (layout.Id, spawn, arrival, facing);
        camera.SetBounds(map.Bounds);
        camera.SnapToTarget();
        lantern.Lit = map.IsDark;
        banner.Announce(layout.Name);
        Sound.Music(GameData.Music.For(layout.Id));
    }

    void OnEntityInteracted(FieldEntity entity, PartyMember who)
    {
        var result = EntityInteraction.Resolve(map!.Layout.Id, entity.Data, GameData.Flags, party.Roster);
        if (result.SwingTo is { } landing)
        {
            SetFlag(result.Flag);
            Run(Swing(entity, landing));
            return;
        }
        if (entity is Chest chest)
        {
            chest.Opened = true;
            Sound.Play("chest");
        }
        if (result.Rests) party.RestoreAll();
        Say(GameData.Dialogue[result.Dialogue], () =>
        {
            SetFlag(result.Flag);
            if (result.Sets is { } sets) SetFlag(sets);
            map?.Refresh(GameData.Flags, party.Roster);
            if (result.Gives is { } item) Give(item);
            if (result.Joins is { } id) Join(GameData.Characters[id], entity, entity.Data.AfterJoin);
            // A shopkeeper who's just started something (Sam's griddle) doesn't open the shop on top of it.
            if (result.Shop is { } shopId && piecesUnderWay == 0) shop.Open(GameData.Shops[shopId]);
            // Campfires are where the journey gets written down (unless the story's about to happen there).
            if (result.Rests && piecesUnderWay == 0) saves.OpenToSave(Save);
        });
    }

    /// <summary>
    /// Over a drop on a rope: Sue's lasso goes out to the far side, the leader swings across on it,
    /// and the rest of the party comes over behind.
    /// </summary>
    async Task Swing(FieldEntity post, GridPoint landing)
    {
        if (map is null) return;
        Controls.Lock(this);
        var members = party.OnField.ToList();
        var masks = members.ToDictionary(m => m, m => m.CollisionMask);
        try
        {
            var lead = party.Leader;
            var from = lead.GlobalPosition;
            var to = FieldMap.StandingSpot(landing);
            var way = to - from;
            foreach (var m in members)
            {
                m.CollisionMask = 0;
                if (m != lead) m.Visible = false;
            }
            var rope = new Line2D { Width = 2, DefaultColor = new Color("6a4422"), ZIndex = 8 };
            map.AddChild(rope);
            // The loop catches high on the far side, past where they'll land.
            var anchor = to + way.Normalized() * 10 + new Vector2(0, -34);
            const double time = 0.75;
            for (var t = 0.0; t < time; t += GetPhysicsProcessDeltaTime())
            {
                var k = (float)(t / time);
                var at = from.Lerp(to, k) + new Vector2(0, -Mathf.Sin(k * Mathf.Pi) * 20);
                lead.GlobalPosition = at;
                rope.Points = [rope.ToLocal(anchor), rope.ToLocal(at + new Vector2(0, -16))];
                await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            }
            rope.QueueFree();
            party.Teleport(to, FacingRules.FromMovement(way.X, way.Y, Facing.Down));
        }
        finally
        {
            foreach (var m in members)
            {
                if (!IsInstanceValid(m)) continue;
                m.CollisionMask = masks[m];
                m.Visible = true;
            }
            Controls.Unlock(this);
        }
    }

    /// <summary>An NPC steps out of the scenery and into the party, right where they stood.</summary>
    void Join(CharacterDef character, FieldEntity npc, string? afterJoin)
    {
        var facing = npc is Npc person ? person.Facing : Facing.Down;
        var at = npc.Position;
        npc.QueueFree();
        var result = party.Join(character, map!.Actors, at, facing);
        TeachFinishedQuests(party.Roster[character.Id]);
        var line = result == JoinResult.Reserve
            ? $"{character.Name} joined the party! (Waiting in reserve.)"
            : $"{character.Name} joined the party!";
        var lines = new List<DialogueLine> { new(null, line) };
        if (afterJoin is not null) lines.AddRange(GameData.Dialogue[afterJoin]);
        Say(lines, () => SetFlag($"joined:{character.Id}"));
    }

    void Wire(Enemy enemy)
    {
        enemy.Engaged += battles.Begin;
        enemy.TurnBased = () => map is not null && BattleDirector.TurnsOn(map);
        enemy.BattleOn = () => battles.IsActive;
        enemy.Targets = () => party.OnField;
        enemy.Steered = () => party.Leader;
        enemy.Defeated += OnEnemyDefeated;
    }

    void OnEnemyDefeated(Enemy enemy)
    {
        var def = enemy.Def;
        Sound.Play("defeat");
        party.Pack.Money += def.Money;
        // What it's worth to whoever's leading (less once they've outgrown it).
        var xp = Leveling.XpFrom(def.Xp, party.Leader.State.Level, def.Level);
        var spoils = def.Money > 0 ? $"+{xp} XP  +${def.Money}" : $"+{xp} XP";
        if (def.Xp > 0 || def.Money > 0) DamageNumber.Spawn(enemy.GetParent(), enemy.GlobalPosition + new Vector2(0, -30), spoils, Ui.Accent);
        foreach (var member in party.GainXp(def.Xp, def.Level))
        {
            member.CelebrateLevel();
            Sound.Play("levelup");
            notice.Post($"{member.State.Def.Name} reached level {member.State.Level}!", Ui.Accent);
        }
        if (def.Drop is { } drop && luck.NextDouble() < def.DropChance) Give(drop);

        if (enemy.Spawn.Flag is { } flag) SetFlag(flag);
        if (enemy.Spawn.Dialogue is { } said) Run(SayAfter(0.8, said));
    }

    /// <summary>Puts an item in the pack and says so.</summary>
    void Give(string itemId)
    {
        party.Pack.Add(itemId);
        Sound.Play("item");
        notice.Post($"Got {GameData.Items[itemId].Name}.");
    }

    // ---- The world map --------------------------------------------------------------------------

    /// <summary>The open road: pick a region to travel to, or step back off the road and stay.</summary>
    void OpenWorldMap(MapExit exit, MapLayout layout)
    {
        var here = GameData.World.RegionOf(layout.Id)?.Id;
        worldMap.Open(GameData.World, here,
            region => Run(Travel(region.EntryMap!, region.EntrySpawn!, Facing.Up)),
            () =>
            {
                // Staying: back off the exit so it doesn't fire again straight away.
                var onward = FacingFrom(exit, layout).Step();
                var back = party.Leader.Position - new Vector2(onward.X, onward.Y) * 24;
                party.Teleport(back, FacingFrom(exit, layout) switch
                {
                    Facing.Up => Facing.Down,
                    Facing.Down => Facing.Up,
                    Facing.Left => Facing.Right,
                    _ => Facing.Left,
                });
                camera.SnapToTarget();
            });
    }

    // ---- Saving and loading ---------------------------------------------------------------------

    void Save(int slot)
    {
        var leader = party.Leader;
        var save = SaveGame.Capture(party.Roster, party.Pack, GameData.Flags, party.Gauge) with
        {
            SavedAt = DateTime.Now,
            PlaySeconds = playSeconds,
            Map = map!.Layout.Id,
            Place = map.Layout.Name,
            X = leader.Position.X,
            Y = leader.Position.Y,
            Facing = leader.Facing.ToString(),
        };
        var error = SaveFiles.Write(slot, save);
        if (error == Error.Ok) Sound.Play("save");
        if (error != Error.Ok) notice.Post($"Couldn't save: {error}.");
    }

    /// <param name="spawn">Where on the map to start, instead of the save's position (a checkpoint).</param>
    async Task LoadGame(SaveData save, string? spawn = null)
    {
        if (!GameData.Characters.Contains(CharacterBook.LeadId)) return;
        if (save.LeadName is { Length: > 0 } name) GameData.Characters.Rename(CharacterBook.LeadId, name);
        HitStop.Clear();
        notice.Clear();
        GameData.ResetWorld(SaveGame.RestoreFlags(save));
        party.Load(SaveGame.RestoreParty(save, GameData.Characters, GameData.Items), SaveGame.RestorePack(save, GameData.Items), save.Gauge);
        playSeconds = save.PlaySeconds;
        var facing = Enum.TryParse<Facing>(save.Facing, out var f) ? f : Facing.Down;
        if (spawn is not null) await Travel(save.Map, spawn, Facing.Up, fadeOut: false);
        else await Travel(save.Map, null, facing, at: new Vector2(save.X, save.Y));
    }

    async Task SayAfter(double seconds, string conversation)
    {
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        Say(GameData.Dialogue[conversation]);
    }

    // ---- Flags, quests and rewards --------------------------------------------------------------

    /// <summary>Sets a world flag and lets the quest log catch up.</summary>
    void SetFlag(string flag)
    {
        if (!GameData.Flags.Set(flag)) return;
        DevTools.Log($"flag {flag}");
        if (GameData.Acts.OpenedBy(flag) is { } act) Run(OpenAct(act));
        switch (GameData.SetPieces.StartedBy(flag))
        {
            case FlashbackDef flashback when present is null:
                Run(Piece(BeginFlashback(flashback)));
                break;
            case RaceDef race:
                Run(Piece(Race(race)));
                break;
            case FlightDef flight:
                Run(Piece(Fly(flight)));
                break;
            case TravelDef travel:
                Run(Piece(Carry(travel)));
                break;
            case GriddleDef griddle:
                Run(Piece(Griddle(griddle)));
                break;
            case SteelDef steel:
                Run(Piece(Steel(steel)));
                break;
            case ShowDef show:
                Run(Piece(Show(show)));
                break;
        }
        if (GameData.SetPieces.EndedBy(flag) is { } ended && present is not null) Run(EndFlashback(ended));
        // Flags that wait for several others (three seeds planted, say).
        foreach (var all in GameData.SetPieces.All.OfType<AllOfDef>().ToList())
            if (!GameData.Flags.Has(all.Sets) && all.Of.All(GameData.Flags.Has)) SetFlag(all.Sets);
        if (map is not null)
        {
            map.Refresh(GameData.Flags, party.Roster);
            lantern.Lit = map.IsDark;
        }
        foreach (var e in GameData.QuestLog.Update(GameData.Flags))
        {
            switch (e.Kind)
            {
                case QuestEventKind.Started:
                    notice.Post($"New quest: {e.Quest.Name}", Ui.Accent);
                    if (e.Stage is { } first) notice.Post(first.Goal);
                    break;
                case QuestEventKind.Advanced:
                    notice.Post(e.Stage!.Goal);
                    break;
                case QuestEventKind.Completed:
                    notice.Post($"Quest complete: {e.Quest.Name}!", Ui.Accent);
                    Reward(e.Quest);
                    break;
            }
        }
    }

    void Reward(QuestDef quest)
    {
        foreach (var member in party.Roster.Roster)
        {
            foreach (var id in quest.Rewards.Techs.GetValueOrDefault(member.Id, []))
            {
                if (member.Learn(id)) notice.Post($"{member.Def.Name} learned {GameData.Techs[id].Name}!", Ui.Accent);
            }
        }
        foreach (var legend in GameData.Legends.All.Where(l => l.Quest == quest.Id))
        {
            // The legend's thanks come with a full gauge, so the feat can be tried straight away.
            party.Gauge.Value = LegendGauge.Max;
            notice.Post(Ui.Fill($"{legend.Name} will answer your call!"), Ui.Accent);
            notice.Post("Fill the legend gauge, then call from the tech menu.");
        }
    }

    /// <summary>Someone joining late still gets what finished quests taught them.</summary>
    static void TeachFinishedQuests(PartyMemberState member)
    {
        foreach (var quest in GameData.Quests.All.Where(q => GameData.QuestLog.IsComplete(q.Id, GameData.Flags)))
            foreach (var id in quest.Rewards.Techs.GetValueOrDefault(member.Id, []))
                member.Learn(id);
    }

    static IEnumerable<LegendDef> KnownLegends() =>
        GameData.Legends.All.Where(l => GameData.QuestLog.IsComplete(l.Quest, GameData.Flags));

    /// <summary>Spends the full gauge on a legend's Great Feat, hitting every enemy in the battle (or, outside one, on screen).</summary>
    async Task Summon(LegendDef legend)
    {
        if (feat.IsPlaying || !party.Gauge.Spend()) return;
        var centre = camera.GetScreenCenterPosition();
        var half = GetViewport().GetVisibleRect().Size / camera.Zoom / 2 + new Vector2(16, 16);
        var view = new Rect2(centre - half, half * 2);
        // In a battle, only the enemies in it; otherwise everything on screen.
        var targets = battles.IsActive
            ? battles.Foes.ToList()
            : (map?.Enemies ?? []).Where(e => IsInstanceValid(e) && !e.IsDown && view.HasPoint(e.GlobalPosition)).ToList();
        await feat.Play(legend, targets);
    }

    // ---- Losing ---------------------------------------------------------------------------------

    /// <summary>Lets the last one fall, then stops the game and offers to try again.</summary>
    async Task PartyWiped()
    {
        Controls.Lock(gameOver);
        await ToSignal(GetTree().CreateTimer(1.2), SceneTreeTimer.SignalName.Timeout);
        gameOver.Open();
    }

    /// <summary>Back on your feet where you last arrived; the map and its enemies start over.</summary>
    async Task TryAgain()
    {
        HitStop.Clear();
        party.RestoreAll();
        Controls.Unlock(gameOver);
        await Travel(checkpoint.Map, checkpoint.Spawn, checkpoint.Facing, at: checkpoint.Spawn is null ? checkpoint.At : null);
    }

    /// <summary>The way to face on arrival: onward, away from the edge of the map the exit was on.</summary>
    static Facing FacingFrom(MapExit exit, MapLayout from)
    {
        if (exit.At.X + exit.Width >= from.Width) return Facing.Right;
        if (exit.At.X == 0) return Facing.Left;
        return exit.At.Y == 0 ? Facing.Up : Facing.Down;
    }

    void OnDevCommand(string name, string arg)
    {
        switch (name)
        {
            case "spawnnear" when arg.Split('/') is [var near, var dx, var dy] && GameData.Enemies.Contains(near) && map is not null
                                  && int.TryParse(dx, out var ox) && int.TryParse(dy, out var oy):
                var tile = new GridPoint((int)party.Leader.Position.X / 16 + ox, (int)party.Leader.Position.Y / 16 + oy);
                Wire(map.SpawnEnemy(near, tile, GameData.Enemies));
                break;
            case "battle" when arg.Split('/') is [var kind, var id]:
                battles.DevAct(kind, id);
                break;
            case "griddle":
                GriddleScreen.Autopilot = arg != "off";
                break;
            case "herd":
                HerdMover.Autopilot = arg != "off";
                break;
            case "steel":
                SteelScreen.Autopilot = arg != "off";
                break;
            case "race":
                RaceScreen.Autopilot = arg != "off";
                break;
            case "join" when GameData.Characters.Contains(arg) && map is not null:
                party.Join(GameData.Characters[arg], map.Actors, party.Leader.Position, party.Leader.Facing);
                SetFlag($"joined:{arg}");
                break;
            case "place" when map is not null && arg.Split('/') is [var x, var y] && int.TryParse(x, out var tx) && int.TryParse(y, out var ty):
                party.Teleport(FieldMap.StandingSpot(new GridPoint(tx, ty)), Facing.Down);
                camera.SnapToTarget();
                break;
            case "ko" when party.OnField.FirstOrDefault(m => m.State.Id == arg) is { } member:
                member.TakeHit(new Hit(9999, 999, 0, member.GlobalPosition));
                break;
            case "hurt" when arg.Split('/') is [var id, var amount] && int.TryParse(amount, out var hp) &&
                             party.OnField.FirstOrDefault(m => m.State.Id == id) is { } hurt:
                hurt.State.Hp -= hp;
                break;
            case "wipe":
                foreach (var member in party.OnField) member.TakeHit(new Hit(9999, 999, 0, member.GlobalPosition));
                break;
            case "flag":
                SetFlag(arg);
                map?.Refresh(GameData.Flags, party.Roster);
                break;
            case "spawn" when arg.Split('/') is [var kind, var sx, var sy] && GameData.Enemies.Contains(kind) && map is not null &&
                              int.TryParse(sx, out var x) && int.TryParse(sy, out var y):
                Wire(map.SpawnEnemy(kind, new GridPoint(x, y), GameData.Enemies));
                break;
            case "smite" when int.TryParse(arg, out var power) && map is not null:
                foreach (var enemy in map.Enemies.Where(e => IsInstanceValid(e) && !e.IsDown).ToList())
                    enemy.TakeHit(new Hit(power, 20, 100, enemy.GlobalPosition + Vector2.Up));
                break;
            case "give" when GameData.Items.Contains(arg):
                Give(arg);
                break;
            case "money" when int.TryParse(arg, out var cash):
                party.Pack.Money += cash;
                break;
            case "xp" when int.TryParse(arg, out var xp):
                foreach (var member in party.GainXp(xp)) member.CelebrateLevel();
                break;
            case "name" when arg.Length > 0:
                Rename(arg);
                break;
            case "say" when GameData.Dialogue.Contains(arg):
                Say(GameData.Dialogue[arg]);
                break;
            case "where":
                GD.Print($"[dev] {map?.Layout.Id} leader at {party.Leader.Position} (tile {(int)party.Leader.Position.X / 16}, {(int)party.Leader.Position.Y / 16}), locked={Controls.IsLocked}, paused={GetTree().Paused}, weather={map?.Weather.Kind}");
                break;
            case "gauge" when int.TryParse(arg, out var value):
                party.Gauge.Value = value;
                break;
            case "unflag":
                GameData.Flags.Clear(arg);
                break;
            case "goto" when arg.Split('/') is [var mapId, var spawn]:
                Run(Travel(mapId, spawn, Facing.Down));
                break;
            default:
                GD.PushError($"[dev] can't {name}:{arg}");
                break;
        }
    }

    /// <summary>Starts an async step from Godot code, reporting rather than swallowing anything it throws.</summary>
    static async void Run(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception e)
        {
            GD.PushError(e.ToString());
        }
    }
}
