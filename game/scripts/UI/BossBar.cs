using Godot;

namespace TallTales.Game;

/// <summary>A boss's name and health along the bottom of the screen, from when it joins the fight until it falls.</summary>
public partial class BossBar : CanvasLayer
{
    const int Width = 220;

    VBoxContainer root = null!;
    Label name = null!;
    StatBar bar = null!;
    Enemy? boss;

    /// <summary>The enemies on the current map.</summary>
    public Func<IEnumerable<Enemy>> Enemies { get; set; } = () => [];

    public override void _Ready()
    {
        Layer = 12;
        root = new VBoxContainer { Visible = false, CustomMinimumSize = new Vector2(Width, 0) };
        root.AddThemeConstantOverride("separation", 1);
        // Along the bottom, clear of the area name and quest notices at the top.
        root.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        root.GrowHorizontal = Control.GrowDirection.Both;
        root.GrowVertical = Control.GrowDirection.Begin;
        root.OffsetBottom = -8;
        AddChild(root);
        name = Ui.Label("", 10, Ui.Accent);
        name.HorizontalAlignment = HorizontalAlignment.Center;
        name.AddThemeConstantOverride("outline_size", 3);
        name.AddThemeColorOverride("font_outline_color", new Color("20160e"));
        root.AddChild(name);
        bar = new StatBar { Fill = new Color("e04a3a"), CustomMinimumSize = new Vector2(Width, 5) };
        root.AddChild(bar);
    }

    public override void _Process(double delta)
    {
        if (boss is not null && (!IsInstanceValid(boss) || boss.IsDown)) boss = null;
        // A boss shows up on the bar once it's after someone, and stays until it falls.
        boss ??= Enemies().FirstOrDefault(e => IsInstanceValid(e) && e.Def.Boss && !e.IsDown && e.Target is not null);
        root.Visible = boss is not null;
        if (boss is null) return;
        name.Text = boss.Def.Name;
        bar.Fraction = (float)boss.Hp / boss.Def.MaxHp;
    }
}
