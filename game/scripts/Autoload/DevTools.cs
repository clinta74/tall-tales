using Godot;

namespace TallTales.Game;

/// <summary>
/// Scripted input and screenshots for checking the game without a person at the keyboard. Pass
/// steps after <c>--</c>, comma-separated:
/// <code>tales -- --steps=wait:1,move_right:0.8,interact,wait:0.5,shot:C:/tmp/a.png,quit</code>
/// <list type="bullet">
/// <item><c>action:seconds</c> holds an input action that long; a bare <c>action</c> taps it</item>
/// <item><c>wait:seconds</c> does nothing for that long</item>
/// <item><c>shot:path</c> saves the screen as a PNG</item>
/// <item><c>quit</c> exits</item>
/// </list>
/// Does nothing without <c>--steps</c>.
/// </summary>
public partial class DevTools : Node
{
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

    static double Seconds(string? arg) =>
        double.TryParse(arg, System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : throw new FormatException($"'{arg}' isn't a number of seconds");

    SignalAwaiter Wait(double seconds) => ToSignal(GetTree().CreateTimer(seconds, processAlways: true), SceneTreeTimer.SignalName.Timeout);

    static void Send(string action, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = pressed ? 1 : 0 });
}
