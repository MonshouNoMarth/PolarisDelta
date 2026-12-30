using Godot;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Presentation.Theme;

/// <summary>
/// Estética de instrumento científico: paleta oscura neutra de alto contraste, controles planos
/// (<see cref="StyleBoxFlat"/>) sin esquinas redondeadas y tipografía monoespaciada con cifras tabulares.
/// Temas claro, oscuro y noche (<see cref="ThemeKind"/>); se construye al arrancar y al cambiar de tema
/// (acción del usuario).
/// </summary>
public static class InstrumentTheme
{
    private static ThemePalette _palette = ThemePalette.Dark;

    /// <summary>Tema activo. Cambiarlo con <see cref="Build"/> y redibujar los controles con <c>_Draw</c>.</summary>
    public static ThemeKind Kind { get; private set; } = ThemeKind.Dark;

    // Colores del tema activo: propiedades (sin asignación) para que _Draw siempre lea el tema vigente.
    public static Color Background => _palette.Background;
    public static Color Panel => _palette.Panel;
    public static Color Surface => _palette.Surface;
    public static Color SurfaceAlt => _palette.SurfaceAlt;
    public static Color Border => _palette.Border;
    public static Color Grid => _palette.Grid;
    public static Color Text => _palette.Text;
    public static Color TextStrong => _palette.TextStrong;
    public static Color TextDim => _palette.TextDim;
    public static Color TextFaint => _palette.TextFaint;
    public static Color Accent => _palette.Accent;
    public static Color AccentDim => _palette.AccentDim;
    public static Color Warm => _palette.Warm;
    public static Color Error => _palette.Error;

    /// <summary>Aspectos: tensos (90°, 180°), armónicos (60°, 120°) y conjunción.</summary>
    public static Color AspectHard => _palette.AspectHard;
    public static Color AspectSoft => _palette.AspectSoft;
    public static Color AspectNeutral => _palette.AspectNeutral;

    /// <summary>Color de un aspecto según su familia (tenso, armónico o conjunción). Sin asignación.</summary>
    public static Color AspectColor(AspectType type) => type switch
    {
        AspectType.Square or AspectType.Opposition => _palette.AspectHard,
        AspectType.Trine or AspectType.Sextile => _palette.AspectSoft,
        _ => _palette.AspectNeutral,
    };

    /// <summary>
    /// Un color por aspecto (cinco tonos distinguibles): conjunción neutra, sextil verde, cuadratura roja, trígono
    /// azul y oposición violeta. Para vistas donde importa el aspecto concreto (ciclos). Sin asignación.
    /// </summary>
    public static Color AspectDistinct(AspectType type) => type switch
    {
        AspectType.Sextile => _palette.AspectSextile,
        AspectType.Square => _palette.AspectHard,
        AspectType.Trine => _palette.AspectSoft,
        AspectType.Opposition => _palette.AspectOpposition,
        _ => _palette.AspectNeutral,
    };

    private static Font? _mono;

    /// <summary>
    /// JetBrains Mono incluida en <c>fonts/</c> (todas sus cifras tienen el mismo ancho), con los glifos astronómicos
    /// (♈ ☉ …) y letras poco comunes en <c>PolarisDeltaSymbols</c> (<c>tools/build_fonts.py</c>): mismo aspecto en
    /// todas las plataformas. Las fuentes del sistema solo se usan para escrituras que ninguna de las dos tiene
    /// (árabe, tailandés… en algún nombre de lugar).
    /// </summary>
    public static Font Mono => _mono ??= CreateMono();

    public static Godot.Theme Build(ThemeKind kind = ThemeKind.Dark)
    {
        Kind = kind;
        _palette = ThemePalette.For(kind);
        var theme = new Godot.Theme { DefaultFont = Mono, DefaultFontSize = 14 };

        StyleBoxFlat normal = Box(Surface, Border);
        StyleBoxFlat hover = Box(SurfaceAlt, Grid);
        StyleBoxFlat pressed = Box(AccentDim, Accent);
        StyleBoxFlat disabled = Box(Panel, Border);
        StyleBoxFlat focus = Box(new Color(0, 0, 0, 0), Accent);
        focus.DrawCenter = false;

        foreach (string type in new[] { "Button", "OptionButton" })
        {
            theme.SetStylebox("normal", type, normal);
            theme.SetStylebox("hover", type, hover);
            theme.SetStylebox("pressed", type, pressed);
            theme.SetStylebox("hover_pressed", type, pressed);
            theme.SetStylebox("disabled", type, disabled);
            theme.SetStylebox("focus", type, focus);
            theme.SetColor("font_color", type, Text);
            theme.SetColor("font_hover_color", type, Text);
            theme.SetColor("font_focus_color", type, Text);
            theme.SetColor("font_pressed_color", type, TextStrong);
            theme.SetColor("font_hover_pressed_color", type, TextStrong);
            theme.SetColor("font_disabled_color", type, TextFaint);
        }

        theme.SetStylebox("normal", "LineEdit", Box(Panel, Border));
        theme.SetStylebox("focus", "LineEdit", focus);
        theme.SetColor("font_color", "LineEdit", Text);
        theme.SetColor("font_placeholder_color", "LineEdit", TextFaint);
        theme.SetColor("caret_color", "LineEdit", Accent);

        theme.SetStylebox("panel", "Panel", Box(Background, Background));
        theme.SetStylebox("panel", "PanelContainer", Box(Panel, Border));
        theme.SetStylebox("panel", "PopupMenu", Box(Panel, Border));
        theme.SetColor("font_color", "PopupMenu", Text);
        theme.SetColor("font_hover_color", "PopupMenu", TextStrong);
        theme.SetStylebox("hover", "PopupMenu", Box(AccentDim, AccentDim));

        theme.SetColor("font_color", "Label", Text);
        // Etiquetas secundarias (títulos de grupo en las barras): theme_type_variation = "DimLabel".
        theme.SetTypeVariation("DimLabel", "Label");
        theme.SetColor("font_color", "DimLabel", TextDim);

        theme.SetColor("font_color", "LinkButton", Accent);
        theme.SetColor("font_hover_color", "LinkButton", TextStrong);
        theme.SetColor("font_pressed_color", "LinkButton", TextStrong);
        theme.SetColor("font_hover_pressed_color", "LinkButton", TextStrong);
        theme.SetColor("default_color", "RichTextLabel", Text);
        theme.SetColor("selection_color", "RichTextLabel", AccentDim);

        theme.SetStylebox("panel", "ItemList", Box(Panel, Border));
        theme.SetStylebox("focus", "ItemList", focus);
        theme.SetStylebox("selected", "ItemList", Box(AccentDim, AccentDim));
        theme.SetStylebox("selected_focus", "ItemList", Box(AccentDim, Accent));
        theme.SetStylebox("hovered", "ItemList", Box(SurfaceAlt, SurfaceAlt));
        theme.SetStylebox("cursor", "ItemList", focus);
        theme.SetStylebox("cursor_unfocused", "ItemList", focus);
        theme.SetColor("font_color", "ItemList", Text);
        theme.SetColor("font_selected_color", "ItemList", TextStrong);
        theme.SetColor("font_hovered_color", "ItemList", TextStrong);
        theme.SetColor("guide_color", "ItemList", new Color(0, 0, 0, 0));

        theme.SetStylebox("panel", "AcceptDialog", Box(Panel, Border));
        theme.SetConstant("title_height", "Window", TitleHeight);
        theme.SetConstant("close_h_offset", "Window", 26);
        theme.SetStylebox("embedded_border", "Window", WindowFrame(SurfaceAlt));
        theme.SetStylebox("embedded_unfocused_border", "Window", WindowFrame(Panel));
        theme.SetColor("title_color", "Window", Text);
        theme.SetIcon("close", "Window", CloseIcon(TextDim));
        theme.SetIcon("close_pressed", "Window", CloseIcon(TextStrong));

        // El icono sin marcar del tema por defecto es casi del color del fondo.
        theme.SetIcon("unchecked", "CheckBox", CheckIcon(TextDim, false));
        theme.SetIcon("checked", "CheckBox", CheckIcon(TextStrong, true));
        theme.SetStylebox("panel", "PopupPanel", Box(Panel, Border));

        theme.SetStylebox("read_only", "LineEdit", Box(Background, Border));
        theme.SetColor("font_uneditable_color", "LineEdit", TextDim);
        theme.SetColor("selection_color", "LineEdit", AccentDim);

        theme.SetStylebox("panel", "TooltipPanel", Box(Panel, Border));
        theme.SetColor("font_color", "TooltipLabel", Text);
        theme.SetColor("font_separator_color", "PopupMenu", TextDim);
        theme.SetColor("font_disabled_color", "PopupMenu", TextFaint);
        theme.SetStylebox("separator", "HSeparator", Line(Border, false));

        var sliderTrack = Box(Surface, Border);
        sliderTrack.ContentMarginTop = 3;
        sliderTrack.ContentMarginBottom = 3;
        theme.SetStylebox("slider", "HSlider", sliderTrack);
        theme.SetStylebox("grabber_area", "HSlider", Box(AccentDim, AccentDim));
        theme.SetStylebox("grabber_area_highlight", "HSlider", Box(Accent, Accent));

        theme.SetConstant("separation", "HBoxContainer", 4);
        theme.SetConstant("separation", "VBoxContainer", 6);
        theme.SetStylebox("separator", "VSeparator", Line(Border, true));
        return theme;
    }

    private static StyleBoxFlat Box(Color background, Color border)
    {
        return new StyleBoxFlat
        {
            BgColor = background,
            BorderColor = border,
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            ContentMarginLeft = 10,
            ContentMarginRight = 10,
            ContentMarginTop = 4,
            ContentMarginBottom = 4,
            AntiAliasing = false,
        };
    }

    private const int TitleHeight = 34;

    /// <summary>Marco de un diálogo: el fondo se extiende hacia arriba para cubrir la barra de título.</summary>
    private static StyleBoxFlat WindowFrame(Color background)
    {
        StyleBoxFlat frame = Box(background, Border);
        frame.ExpandMarginTop = TitleHeight;
        frame.ExpandMarginLeft = 1;
        frame.ExpandMarginRight = 1;
        frame.ExpandMarginBottom = 1;
        return frame;
    }

    /// <summary>Casilla de 16 px (SVG: nítida en HiDPI), vacía o con la marca.</summary>
    private static DpiTexture CheckIcon(Color color, bool isChecked) => Icon(color,
        "<rect x='1.75' y='1.75' width='12.5' height='12.5'/>" + (isChecked ? "<path d='M4.5 8.2 7 10.7 11.5 5.3'/>" : ""));

    private static DpiTexture CloseIcon(Color color) => Icon(color, "<path d='M4 4 12 12M12 4 4 12'/>");

    private static DpiTexture Icon(Color color, string shapes) => DpiTexture.CreateFromString(
        "<svg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 16 16'>" +
        "<g fill='none' stroke='#" + color.ToHtml(false) + "' stroke-width='1.5'>" + shapes + "</g></svg>");

    private static StyleBoxLine Line(Color color, bool vertical) => new() { Color = color, Thickness = 1, Vertical = vertical };

    private static Font CreateMono()
    {
        var mono = GD.Load<FontFile>("res://fonts/JetBrainsMono-Regular.ttf");
        mono.Fallbacks = [GD.Load<FontFile>("res://fonts/PolarisDeltaSymbols.ttf")];
        return mono;
    }
}
