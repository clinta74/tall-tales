using Godot;
using TallTales.Core.Dialogue;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using TallTales.Core.Party;

namespace TallTales.Game;

/// <summary>
/// The main scene: owns the party, the camera and the UI layers, loads field maps and moves the
/// party between them, and turns entity interactions into dialogue, world flags and party joins.
/// </summary>
public partial class GameRoot : Node
{
    const string StartMap = "tutorial_town";
    const string StartSpawn = "start";

    Node2D mapHost = null!;
    PartyController party = null!;
    ScreenFade fade = null!;
    AreaBanner banner = null!;
    DialogueBox dialogue = null!;
    GameOverScreen gameOver = null!;
    PartyCamera camera = null!;

    FieldMap? map;
    bool travelling;

    /// <summary>Where the party last arrived, which is where "Try again" starts from.</summary>
    (string Map, string Spawn, Facing Facing) checkpoint = (StartMap, StartSpawn, Facing.Down);

    public override void _Ready()
    {
        mapHost = GetNode<Node2D>("MapHost");
        party = GetNode<PartyController>("Party");
        fade = GetNode<ScreenFade>("ScreenFade");
        banner = GetNode<AreaBanner>("AreaBanner");
        dialogue = GetNode<DialogueBox>("DialogueBox");
        gameOver = GetNode<GameOverScreen>("GameOverScreen");
        camera = GetNode<PartyCamera>("PartyCamera");

        party.Start(GameData.Characters.Lead, camera);
        party.Wiped += () => Run(PartyWiped());
        gameOver.Retry += () => Run(TryAgain());
        GetNode<PartyHud>("PartyHud").Watch(party);
        GetNode<TacticsScreen>("TacticsScreen").Watch(party);
        GetNode<TechMenu>("TechMenu").Watch(party);
        DevTools.Command += OnDevCommand;

        Run(Travel(StartMap, StartSpawn, Facing.Down, fadeOut: false));
    }

    public override void _ExitTree() => DevTools.Command -= OnDevCommand;

    async Task Travel(string mapId, string spawn, Facing facing, bool fadeOut = true)
    {
        if (travelling) return;
        travelling = true;
        Controls.Lock(this);
        try
        {
            if (fadeOut) await fade.Out();
            LoadMap(GameData.Map(mapId), spawn, facing);
            await fade.In();
        }
        finally
        {
            Controls.Unlock(this);
            travelling = false;
        }
    }

    void LoadMap(MapLayout layout, string spawn, Facing facing)
    {
        party.LeaveMap();
        if (map is not null)
        {
            mapHost.RemoveChild(map);
            map.QueueFree();
        }

        map = new FieldMap();
        map.Build(layout, GameData.Flags, party.Roster, GameData.Enemies);
        foreach (var enemy in map.Enemies) enemy.Targets = () => party.OnField;
        var enemies = map.Enemies;
        party.Enemies = () => enemies.Where(e => IsInstanceValid(e));
        map.ExitReached += exit => Run(Travel(exit.ToMap, exit.ToSpawn, FacingFrom(exit, layout)));
        map.EntityInteracted += OnEntityInteracted;
        mapHost.AddChild(map);

        party.Arrive(map.Actors, map.SpawnPosition(spawn), facing);
        checkpoint = (layout.Id, spawn, facing);
        camera.SetBounds(map.Bounds);
        camera.SnapToTarget();
        banner.Announce(layout.Name);
    }

    void OnEntityInteracted(FieldEntity entity, PartyMember who)
    {
        var result = EntityInteraction.Resolve(map!.Layout.Id, entity.Data, GameData.Flags, party.Roster);
        if (entity is Chest chest) chest.Opened = true;
        if (result.Rests) party.RestoreAll();
        dialogue.Open(GameData.Dialogue[result.Dialogue], () =>
        {
            GameData.Flags.Set(result.Flag);
            if (result.Joins is { } id) Join(GameData.Characters[id], entity, entity.Data.AfterJoin);
        });
    }

    /// <summary>An NPC steps out of the scenery and into the party, right where they stood.</summary>
    void Join(CharacterDef character, FieldEntity npc, string? afterJoin)
    {
        var facing = npc is Npc person ? person.Facing : Facing.Down;
        var at = npc.Position;
        npc.QueueFree();
        var result = party.Join(character, map!.Actors, at, facing);
        var line = result == JoinResult.Reserve
            ? $"{character.Name} joined the party! (Waiting in reserve.)"
            : $"{character.Name} joined the party!";
        var lines = new List<DialogueLine> { new(null, line) };
        if (afterJoin is not null) lines.AddRange(GameData.Dialogue[afterJoin]);
        dialogue.Open(lines);
    }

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
        await Travel(checkpoint.Map, checkpoint.Spawn, checkpoint.Facing);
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
            case "join" when GameData.Characters.Contains(arg) && map is not null:
                party.Join(GameData.Characters[arg], map.Actors, party.Leader.Position, party.Leader.Facing);
                break;
            case "place" when map is not null && arg.Split('/') is [var x, var y] && int.TryParse(x, out var tx) && int.TryParse(y, out var ty):
                party.Teleport(FieldMap.StandingSpot(new GridPoint(tx, ty)), Facing.Down);
                GetNode<PartyCamera>("PartyCamera").SnapToTarget();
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
