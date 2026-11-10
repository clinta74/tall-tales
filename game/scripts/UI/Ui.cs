using Godot;

namespace TallTales.Game;

/// <summary>Shared look for the game's windows: deep blue panels with a pale gold border.</summary>
public static class Ui
{
    public static readonly Color Text = new("f4ecd8");
    public static readonly Color Accent = new("e8c870");

    public static StyleBoxFlat Window() => new()
    {
        BgColor = new Color("1b2448f0"),
        BorderColor = new Color("e8d8a8"),
        BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2,
        CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3,
        ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6,
    };

    public static Label Label(string text = "", int size = 11, Color? color = null)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? Text);
        return label;
    }
}
