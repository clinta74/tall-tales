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

    FieldMap? map;
    bool travelling;

    public override void _Ready()
    {
        mapHost = GetNode<Node2D>("MapHost");
        party = GetNode<PartyController>("Party");
        fade = GetNode<ScreenFade>("ScreenFade");
        banner = GetNode<AreaBanner>("AreaBanner");
        dialogue = GetNode<DialogueBox>("DialogueBox");

        party.Start(GameData.Characters.Lead, GetNode<PartyCamera>("PartyCamera"));
        GetNode<PartyHud>("PartyHud").Watch(party);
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
        map.Build(layout, GameData.Flags, party.Roster);
        map.ExitReached += exit => Run(Travel(exit.ToMap, exit.ToSpawn, FacingFrom(exit, layout)));
        map.EntityInteracted += OnEntityInteracted;
        mapHost.AddChild(map);

        party.Arrive(map.Actors, map.SpawnPosition(spawn), facing);
        var camera = GetNode<PartyCamera>("PartyCamera");
        camera.SetBounds(map.Bounds);
        camera.SnapToTarget();
        banner.Announce(layout.Name);
    }

    void OnEntityInteracted(FieldEntity entity, PartyMember who)
    {
        var result = EntityInteraction.Resolve(map!.Layout.Id, entity.Data, GameData.Flags, party.Roster);
        if (entity is Chest chest) chest.Opened = true;
        dialogue.Open(GameData.Dialogue[result.Dialogue], () =>
        {
            GameData.Flags.Set(result.Flag);
            if (result.Joins is { } id) Join(GameData.Characters[id], entity);
        });
    }

    /// <summary>An NPC steps out of the scenery and into the party, right where they stood.</summary>
    void Join(CharacterDef character, FieldEntity npc)
    {
        var facing = npc is Npc person ? person.Facing : Facing.Down;
        var at = npc.Position;
        npc.QueueFree();
        var result = party.Join(character, map!.Actors, at, facing);
        var line = result == JoinResult.Reserve
            ? $"{character.Name} joined the party! (Waiting in reserve.)"
            : $"{character.Name} joined the party!";
        dialogue.Open([new DialogueLine(null, line)]);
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
