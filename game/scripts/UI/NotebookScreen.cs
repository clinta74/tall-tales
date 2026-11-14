using Godot;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// Gran's notebook, from the pause menu: her tall tales down the left, and the one picked on the
/// right, in her hand, with what Wren found out written underneath once they have.
/// </summary>
public partial class NotebookScreen : CanvasLayer
{
    static readonly Font GranHand = new SystemFont { FontNames = ["Ink Free", "Segoe Print", "Georgia", "serif"] };
    static readonly Font WrenHand = new SystemFont { FontNames = ["Segoe Print", "Segoe UI", "sans-serif"] };
    static readonly Color Paper = new("efe2c0");
    static readonly Color Ink = new("3a2a1a");
    static readonly Color Pencil = new("2a4a7a");

    ColorRect shade = null!;
    VBoxContainer titles = null!;
    Label heading = null!;
    Label gran = null!;
    Label rule = null!;
    Label truth = null!;
    IReadOnlyList<NotebookPage> pages = [];
    int picked;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.6f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var book = new PanelContainer();
        book.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = Paper, BorderColor = new Color("6a3a2a"),
            BorderWidthLeft = 6, BorderWidthRight = 6, BorderWidthTop = 6, BorderWidthBottom = 6,
            CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 8, ContentMarginBottom = 8,
        });
        book.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        (book.OffsetLeft, book.OffsetTop, book.OffsetRight, book.OffsetBottom) = (28, 18, -28, -18);
        shade.AddChild(book);

        var spread = new HBoxContainer();
        spread.AddThemeConstantOverride("separation", 14);
        book.AddChild(spread);

        var left = new VBoxContainer { CustomMinimumSize = new Vector2(170, 0) };
        left.AddThemeConstantOverride("separation", 3);
        spread.AddChild(left);
        left.AddChild(Text("Gran's Tall Tales", 13, Ink, GranHand));
        titles = new VBoxContainer();
        titles.AddThemeConstantOverride("separation", 2);
        left.AddChild(titles);
        var hint = Text("Up/Down: turn pages    Esc: close", 8, new Color(Ink, 0.6f), WrenHand);
        hint.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd | Control.SizeFlags.Expand;
        left.AddChild(hint);

        spread.AddChild(new ColorRect { Color = new Color(Ink, 0.25f), CustomMinimumSize = new Vector2(1, 0) });

        var right = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 6);
        spread.AddChild(right);
        heading = Text("", 14, Ink, GranHand);
        right.AddChild(heading);
        gran = Text("", 11, Ink, GranHand);
        right.AddChild(gran);
        rule = Text("What really happened", 10, new Color(Pencil, 0.8f), WrenHand);
        right.AddChild(rule);
        truth = Text("", 10, Pencil, WrenHand);
        right.AddChild(truth);
    }

    static Label Text(string text, int size, Color colour, Font font)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontOverride("font", font);
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", colour);
        return label;
    }

    public void Open(Action? onClosed = null)
    {
        closed = onClosed;
        pages = GameData.Notebook.Pages(GameData.Flags);
        picked = Math.Clamp(picked, 0, Math.Max(0, pages.Count - 1));
        foreach (var child in titles.GetChildren()) child.QueueFree();
        foreach (var page in pages)
            titles.AddChild(Text(page.Entry.Title, 10, Ink, GranHand));
        Turn();
        shade.Visible = true;
    }

    void Turn()
    {
        var i = 0;
        foreach (var child in titles.GetChildren())
        {
            if (child is not Label label) continue;
            var on = i == picked;
            label.Text = (on ? "▶ " : "") + pages[i].Entry.Title + (pages[i].Complete ? "  ✓" : pages[i].TruthFound ? "  …" : "");
            label.AddThemeColorOverride("font_color", on ? new Color("8a2a1a") : Ink);
            i++;
        }
        if (pages.Count == 0)
        {
            heading.Text = "";
            gran.Text = "The pages are blank.";
            rule.Visible = truth.Visible = false;
            return;
        }
        var page = pages[picked];
        heading.Text = page.Entry.Title;
        gran.Text = string.Join("\n\n", page.Entry.Gran.Select(Ui.Fill));
        rule.Visible = truth.Visible = true;
        truth.Text = !page.TruthFound ? "(Haven't found out yet.)"
            : string.Join("\n\n", page.Truth.Select(Ui.Fill)) + (page.Complete ? "" : "\n\n(There's more to this. I can feel it.)");
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (pages.Count > 0 && (e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true)))
        {
            picked = (picked - 1 + pages.Count) % pages.Count;
            Turn();
        }
        else if (pages.Count > 0 && (e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true)))
        {
            picked = (picked + 1) % pages.Count;
            Turn();
        }
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu"))
        {
            shade.Visible = false;
            var then = closed;
            closed = null;
            then?.Invoke();
        }
        else return;
        GetViewport().SetInputAsHandled();
    }
}
