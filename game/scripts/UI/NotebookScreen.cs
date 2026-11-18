using Godot;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// Gran's notebook, on its own button (and in the pack): her tall tales down the left, and the one
/// picked on the right, with what Wren found out written underneath once they have. The titles are
/// in her hand; the tales themselves are in plain print so they're easy to read, and a long one
/// scrolls. The game waits while it's open.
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
    ScrollContainer page = null!;
    ScrollContainer titleScroll = null!;
    bool pausedIt;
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
        (book.OffsetLeft, book.OffsetTop, book.OffsetRight, book.OffsetBottom) = (14, 10, -14, -10);
        shade.AddChild(book);

        var spread = new HBoxContainer();
        spread.AddThemeConstantOverride("separation", 14);
        book.AddChild(spread);

        var left = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0) };
        left.AddThemeConstantOverride("separation", 3);
        spread.AddChild(left);
        left.AddChild(Text("Gran's Tall Tales", 16, Ink, GranHand));
        titles = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        titles.AddThemeConstantOverride("separation", 3);
        // The list scrolls once there are more tales than fit.
        titleScroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        titleScroll.AddChild(titles);
        left.AddChild(titleScroll);
        var hint = Text("Up/Down: turn pages\nLeft/Right or wheel: read on\nEsc/N: close", 9, new Color(Ink, 0.7f), null);
        hint.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        left.AddChild(hint);

        spread.AddChild(new ColorRect { Color = new Color(Ink, 0.25f), CustomMinimumSize = new Vector2(1, 0) });

        page = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        spread.AddChild(page);
        var right = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        right.AddThemeConstantOverride("separation", 8);
        page.AddChild(right);
        heading = Text("", 22, Ink, GranHand);
        right.AddChild(heading);
        // Plain print for the tales themselves: the hands are pretty, but hard going at length.
        gran = Text("", 16, Ink, null);
        right.AddChild(gran);
        rule = Text("What really happened", 17, Pencil, WrenHand);
        right.AddChild(rule);
        truth = Text("", 16, Pencil, null);
        right.AddChild(truth);
    }

    /// <param name="font">A hand to write it in; null for the game's own print.</param>
    static Label Text(string text, int size, Color colour, Font? font)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        if (font is not null) label.AddThemeFontOverride("font", font);
        label.AddThemeConstantOverride("line_spacing", 2);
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
        foreach (var entry in pages)
            titles.AddChild(Text(entry.Entry.Title, 12, Ink, GranHand));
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
            if (on) Callable.From(() => titleScroll.EnsureControlVisible(label)).CallDeferred();
            i++;
        }
        if (pages.Count == 0)
        {
            heading.Text = "";
            gran.Text = "The pages are blank.";
            rule.Visible = truth.Visible = false;
            return;
        }
        var open = pages[picked];
        heading.Text = open.Entry.Title;
        gran.Text = string.Join("\n\n", open.Entry.Gran.Select(Ui.Fill));
        rule.Visible = truth.Visible = true;
        truth.Text = !open.TruthFound ? "(Haven't found out yet.)"
            : string.Join("\n\n", open.Truth.Select(Ui.Fill)) + (open.Complete ? "" : "\n\n(There's more to this. I can feel it.)");
        page.ScrollVertical = 0;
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
        else if (e.IsActionPressed("ui_right", allowEcho: true) || e.IsActionPressed("move_right", allowEcho: true)) page.ScrollVertical += 40;
        else if (e.IsActionPressed("ui_left", allowEcho: true) || e.IsActionPressed("move_left", allowEcho: true)) page.ScrollVertical -= 40;
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu") || e.IsActionPressed("notebook")) Close();
        else return;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>The notebook button opens it straight from walking about, once Wren has it.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (IsOpen || !e.IsActionPressed("notebook") || Controls.IsLocked || GetTree().Paused) return;
        if (!GameData.Flags.Has(Notebook.HasFlag)) return;
        GetViewport().SetInputAsHandled();
        pausedIt = true;
        GetTree().Paused = true;
        Sound.Play("blip");
        Open();
    }

    void Close()
    {
        shade.Visible = false;
        if (pausedIt)
        {
            pausedIt = false;
            GetTree().Paused = false;
        }
        var then = closed;
        closed = null;
        then?.Invoke();
    }
}
