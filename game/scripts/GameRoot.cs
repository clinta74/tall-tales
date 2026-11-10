using Godot;
using TallTales.Core.Maps;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>
/// The main scene: owns the party, the camera and the UI layers, loads field maps and moves the
/// party between them, and turns entity interactions into dialogue and world flags.
/// </summary>
public partial class GameRoot : Node
{
    const string StartMap = "tutorial_town";
    const string StartSpawn = "start";

    static readonly PackedScene MemberScene = GD.Load<PackedScene>("res://scenes/actors/party/party_member.tscn");

    Node2D mapHost = null!;
    PartyCamera camera = null!;
    ScreenFade fade = null!;
    AreaBanner banner = null!;
    DialogueBox dialogue = null!;

    readonly List<PartyMember> party = new();
    FieldMap? map;
    bool travelling;

    public override void _Ready()
    {
        mapHost = GetNode<Node2D>("MapHost");
        camera = GetNode<PartyCamera>("PartyCamera");
        fade = GetNode<ScreenFade>("ScreenFade");
        banner = GetNode<AreaBanner>("AreaBanner");
        dialogue = GetNode<DialogueBox>("DialogueBox");

        var lead = MemberScene.Instantiate<PartyMember>();
        lead.Name = "Lead";
        lead.IsControlled = true;
        party.Add(lead);
        camera.Target = lead;

        Run(Travel(StartMap, StartSpawn, Facing.Down, fadeOut: false));
    }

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
        foreach (var member in party) member.GetParent()?.RemoveChild(member);
        if (map is not null)
        {
            mapHost.RemoveChild(map);
            map.QueueFree();
        }

        map = new FieldMap();
        map.Build(layout, GameData.Flags);
        map.ExitReached += exit => Run(Travel(exit.ToMap, exit.ToSpawn, FacingFrom(exit, layout)));
        map.EntityInteracted += OnEntityInteracted;
        mapHost.AddChild(map);

        var at = map.SpawnPosition(spawn);
        foreach (var member in party)
        {
            map.Actors.AddChild(member);
            member.Place(at, facing);
        }
        camera.SetBounds(map.Bounds);
        camera.SnapToTarget();
        banner.Announce(layout.Name);
    }

    void OnEntityInteracted(FieldEntity entity, PartyMember who)
    {
        var result = EntityInteraction.Resolve(map!.Layout.Id, entity.Data, GameData.Flags);
        if (entity is Chest chest) chest.Opened = true;
        dialogue.Open(GameData.Dialogue[result.Dialogue], () => GameData.Flags.Set(result.Flag));
    }

    /// <summary>The way to face on arrival: onward, away from the edge of the map the exit was on.</summary>
    static Facing FacingFrom(MapExit exit, MapLayout from)
    {
        if (exit.At.X + exit.Width >= from.Width) return Facing.Right;
        if (exit.At.X == 0) return Facing.Left;
        return exit.At.Y == 0 ? Facing.Up : Facing.Down;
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
