using Godot;

namespace PolarisDelta.Presentation.Theme;

/// <summary>Colores de un tema. Instancias inmutables creadas una vez.</summary>
public sealed class ThemePalette
{
    public required Color Background { get; init; }
    public required Color Panel { get; init; }
    public required Color Surface { get; init; }
    public required Color SurfaceAlt { get; init; }
    public required Color Border { get; init; }
    public required Color Grid { get; init; }
    public required Color Text { get; init; }

    /// <summary>Texto de botones pulsados y elementos resaltados.</summary>
    public required Color TextStrong { get; init; }
    public required Color TextDim { get; init; }
    public required Color TextFaint { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentDim { get; init; }
    public required Color Warm { get; init; }
    public required Color Error { get; init; }
    public required Color AspectHard { get; init; }
    public required Color AspectSoft { get; init; }
    public required Color AspectNeutral { get; init; }

    /// <summary>Sextil y oposición con tono propio (mapa de ciclos), distinto del trígono y la cuadratura.</summary>
    public required Color AspectSextile { get; init; }
    public required Color AspectOpposition { get; init; }

    public static readonly ThemePalette Dark = new()
    {
        Background = new Color("0d0f13"),
        Panel = new Color("14171d"),
        Surface = new Color("1a1e25"),
        SurfaceAlt = new Color("1f242c"),
        Border = new Color("2b313c"),
        Grid = new Color("3a414e"),
        Text = new Color("d8dde5"),
        TextStrong = new Color("ffffff"),
        TextDim = new Color("8b94a3"),
        TextFaint = new Color("5d6573"),
        Accent = new Color("5fb3d9"),
        AccentDim = new Color("27485a"),
        Warm = new Color("e0a458"),
        Error = new Color("e06c5a"),
        AspectHard = new Color("d9705a"),
        AspectSoft = new Color("5fa8d3"),
        AspectNeutral = new Color("c9ced6"),
        AspectSextile = new Color("6cc08b"),
        AspectOpposition = new Color("b98ae0"),
    };

    public static readonly ThemePalette Light = new()
    {
        Background = new Color("e9ecf0"),
        Panel = new Color("f6f7f9"),
        Surface = new Color("ffffff"),
        SurfaceAlt = new Color("eef1f4"),
        Border = new Color("c3c9d2"),
        Grid = new Color("a4adba"),
        Text = new Color("161a21"),
        TextStrong = new Color("000000"),
        TextDim = new Color("4c5564"),
        TextFaint = new Color("7f8896"),
        Accent = new Color("1c6a93"),
        AccentDim = new Color("cfe2ee"),
        Warm = new Color("a95a12"),
        Error = new Color("b8321f"),
        AspectHard = new Color("c0442e"),
        AspectSoft = new Color("2470ad"),
        AspectNeutral = new Color("454d59"),
        AspectSextile = new Color("2e8a4e"),
        AspectOpposition = new Color("7a45b0"),
    };

    /// <summary>Tema nocturno: fondo casi negro y superficies gris azulado, con contraste cómodo y acentos discretos.</summary>
    public static readonly ThemePalette Night = new()
    {
        Background = new Color("080b10"),
        Panel = new Color("10151d"),
        Surface = new Color("151c26"),
        SurfaceAlt = new Color("1c2633"),
        Border = new Color("293747"),
        Grid = new Color("35485d"),
        Text = new Color("cbd5e1"),
        TextStrong = new Color("f1f5f9"),
        TextDim = new Color("8292a6"),
        TextFaint = new Color("59697d"),
        Accent = new Color("79a9d1"),
        AccentDim = new Color("263d54"),
        Warm = new Color("c5a36b"),
        Error = new Color("d87970"),
        AspectHard = new Color("c87570"),
        AspectSoft = new Color("78a9cf"),
        AspectNeutral = new Color("b4c0ce"),
        AspectSextile = new Color("7fb894"),
        AspectOpposition = new Color("a990c9"),
    };

    public static ThemePalette For(ThemeKind kind) => kind switch
    {
        ThemeKind.Light => Light,
        ThemeKind.Night => Night,
        _ => Dark,
    };
}
