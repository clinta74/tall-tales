using Godot;

namespace TallTales.Game;

/// <summary>
/// Scripted input and screenshots for checking the game without a person at the keyboard. Pass
/// steps after <c>--</c>, comma-separated (<c>read</c> reads a conversation through):
/// <code>tales -- --steps=wait:1,move_right:0.8,interact,wait:0.5,shot:C:/tmp/a.png,quit</code>
/// <list type="bullet">
/// <item><c>action:seconds</c> holds an input action that long; a bare <c>action</c> taps it</item>
/// <item><c>wait:seconds</c> does nothing for that long</item>
/// <item><c>shot:path</c> saves the screen as a PNG</item>
/// <item><c>join:character</c> adds a character to the party where the leader stands</item>
/// <item><c>goto:map/spawn</c> travels straight to a map</item>
/// <item><c>place:x/y</c> puts the party on a tile of the current map</item>
/// <item><c>smite:power</c> hits every enemy on the map; <c>where</c> prints where the leader is; <c>name:Name</c> renames the lead</item>
/// <item><c>give:item</c>, <c>money:amount</c>, <c>xp:amount</c> for the pack, purse and levels</item>
/// <item><c>flag:name</c> sets a world flag (quests move on as if it happened); <c>gauge:amount</c> sets the legend gauge</item>
/// <item><c>hurt:character/amount</c> takes HP off a party member without a hit</item>
/// <item><c>ko:character</c> knocks out one party member; <c>wipe</c> knocks out all of them</item>
/// <item><c>quit</c> exits</item>
/// </list>
/// Does nothing without <c>--steps</c>.
/// </summary>
public partial class DevTools : Node
{
    /// <summary>A step for the game itself to carry out (<c>join</c>, <c>goto</c>): name and argument.</summary>
    public static event Action<string, string>? Command;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var steps = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--steps="))?["--steps=".Length..];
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
                    case "join" or "goto" or "place" or "hurt" or "ko" or "wipe" or "flag" or "gauge" or "smite" or "give" or "money" or "xp" or "where" or "name":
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
