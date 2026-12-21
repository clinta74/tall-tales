using Godot;

namespace TallTales.Game;

/// <summary>
/// Scripted input and screenshots for checking the game without a person at the keyboard. Pass
/// steps after <c>--</c>, comma-separated (<c>read</c> reads a conversation through; <c>click:x/y</c>,
/// <c>rclick:x/y</c> and <c>wheel:up|down</c> are the mouse, on a map tile):
/// <code>tales -- --steps=wait:1,move_right:0.8,interact,wait:0.5,shot:C:/tmp/a.png,quit</code>
/// <list type="bullet">
/// <item><c>action:seconds</c> holds an input action that long; a bare <c>action</c> taps it</item>
/// <item><c>wait:seconds</c> does nothing for that long</item>
/// <item><c>shot:path</c> saves the screen as a PNG</item>
/// <item><c>join:character</c> adds a character to the party where the leader stands</item>
/// <item><c>goto:map/spawn</c> travels straight to a map</item>
/// <item><c>say:conversation</c> opens a conversation by its id (to hear its voices)</item>
/// <item><c>place:x/y</c> puts the party on a tile of the current map</item>
/// <item><c>smite:power</c> hits every enemy on the map; <c>where</c> prints where the leader is; <c>name:Name</c> renames the lead</item>
/// <item><c>give:item</c>, <c>money:amount</c>, <c>xp:amount</c> for the pack, purse and levels</item>
/// <item><c>flag:name</c> sets a world flag (quests move on as if it happened); <c>gauge:amount</c> sets the legend gauge</item>
/// <item><c>hurt:character/amount</c> takes HP off a party member without a hit</item>
/// <item><c>ko:character</c> knocks out one party member; <c>wipe</c> knocks out all of them</item>
/// <item><c>spawnnear:enemy/dx/dy</c> puts an enemy that many tiles from the leader; <c>battle:auto/on</c> makes every party turn an attack on the nearest enemy</item>
/// <item><c>herd:on</c> drives a herded animal (Babe) along the map's path as if someone walked behind it; <c>griddle:on</c> makes Paul's griddle skate itself; <c>steel:on</c> turns John Henry's steel on every beat (and every other timing game); <c>race:on</c> poles and steers a race</item>
/// <item><c>battle:combo/tech</c> and <c>battle:legend/id</c> have the battle under way use a combo (its first user, on the nearest enemy) or call a legend, as if picked from the menu</item>
/// <item><c>quit</c> exits</item>
/// </list>
/// Does nothing without <c>--steps</c>.
/// </summary>
public partial class DevTools : Node
{
    /// <summary>A step for the game itself to carry out (<c>join</c>, <c>goto</c>): name and argument.</summary>
    public static event Action<string, string>? Command;

    /// <summary>A scripted run: the game prints what it decides (in battles, say) for the run to check.</summary>
    public static bool Scripted { get; private set; }

    /// <summary>Prints a line for a scripted run to read; nothing otherwise.</summary>
    public static void Log(string line)
    {
        if (Scripted) GD.Print($"[dev] {line}");
    }

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var steps = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--steps="))?["--steps=".Length..];
        Scripted = steps is not null;
        if (steps is not null) Play(steps.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }

    async void Play(string[] steps)
    {
        try
        {
            // Let the main scene finish setting up before the first step.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            foreach (var step in steps)
            {
                var (name, arg) = step.IndexOf(':') is var i and > 0 ? (step[..i], step[(i + 1)..]) : (step, null);
                switch (name)
                {
                    case "wait":
                        await Wait(Seconds(arg));
                        break;
                    case "shot":
                        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                        var error = GetViewport().GetTexture().GetImage().SavePng(arg);
                        GD.Print(error == Error.Ok ? $"[dev] saved {arg}" : $"[dev] couldn't save {arg}: {error}");
                        break;
                    case "join" or "goto" or "place" or "hurt" or "ko" or "wipe" or "flag" or "gauge" or "smite" or "spawn" or "spawnnear" or "battle" or "griddle" or "herd" or "steel" or "race" or "give" or "money" or "xp" or "where" or "name" or "say":
                        Command?.Invoke(name, arg ?? "");
                        await Wait(0.05);
                        break;
                    case "read":
                        // Reads whatever's being said (conversations, act cards, choices with their first answer) until nothing is.
                        await Wait(0.2);
                        for (var n = 0; n < 400 && Talking(); n++)
                        {
                            Send("interact", pressed: true);
                            await Wait(0.05);
                            Send("interact", pressed: false);
                            await Wait(0.15);
                        }
                        await Wait(0.3);
                        break;
                    case "click" or "rclick" or "mclick" when arg?.Split('/') is [var cx, var cy]:
                        // A mouse click on a tile (x/y, fractions allowed), without moving the real pointer.
                        var world = new Vector2(float.Parse(cx, System.Globalization.CultureInfo.InvariantCulture) * 16 + 8,
                            float.Parse(cy, System.Globalization.CultureInfo.InvariantCulture) * 16 + 8);
                        var screen = GetViewport().CanvasTransform * world;
                        var button = name switch { "click" => MouseButton.Left, "mclick" => MouseButton.Middle, _ => MouseButton.Right };
                        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = screen, GlobalPosition = screen });
                        await Wait(0.05);
                        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = screen, GlobalPosition = screen });
                        await Wait(0.05);
                        break;
                    case "wheel":
                        var wheel = arg == "up" ? MouseButton.WheelUp : MouseButton.WheelDown;
                        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = wheel, Pressed = true });
                        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = wheel, Pressed = false });
                        await Wait(0.05);
                        break;
                    case "quit":
                        GetTree().Quit();
                        return;
                    default:
                        if (!InputMap.HasAction(name))
                        {
                            GD.PushError($"[dev] no input action called '{name}'");
                            break;
                        }
                        Send(name, pressed: true);
                        await Wait(arg is null ? 0.05 : Seconds(arg));
                        Send(name, pressed: false);
                        await Wait(0.05);
                        break;
                }
            }
        }
        catch (Exception e)
        {
            GD.PushError($"[dev] {e}");
        }
    }

    /// <summary>Whether a conversation or an act card is up.</summary>
    bool Talking() =>
        GetTree().Root.FindChild("DialogueBox", true, false) is DialogueBox { IsOpen: true }
        || GetTree().Root.FindChild("ActCard", true, false) is ActCard { IsShowing: true };

    static double Seconds(string? arg) =>
        double.TryParse(arg, System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : throw new FormatException($"'{arg}' isn't a number of seconds");

    SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds, processAlways: true), SceneTreeTimer.SignalName.Timeout);

    static void Send(string action, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = pressed ? 1 : 0 });
}
