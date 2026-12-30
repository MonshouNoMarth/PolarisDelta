using System;
using Godot;

namespace PolarisDelta.Presentation.About;

/// <summary>
/// «Acerca de»: autoría, licencia, código fuente y atribución de los datos, con los textos completos de las licencias.
/// </summary>
/// <remarks>Se construye una vez y se reutiliza; cada texto largo se carga la primera vez que se elige.</remarks>
public partial class AboutDialog : AcceptDialog
{
    private const string SourceUrl = "https://github.com/MonshouNoMarth/PolarisDelta";

    private static readonly Vector2I DialogSize = new(900, 620);

    private Button _summaryButton = null!;
    private Control _summary = null!;
    private RichTextLabel _text = null!;

    public override void _Ready()
    {
        Title = "Acerca de Polaris Delta";
        OkButtonText = "Cerrar";
        Exclusive = true;
        MinSize = DialogSize;

        _summary = BuildSummary();
        _text = new RichTextLabel
        {
            Visible = false,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SelectionEnabled = true,
            FocusMode = Control.FocusModeEnum.Click,
        };

        var tabs = new HBoxContainer();
        var group = new ButtonGroup();
        _summaryButton = Tab(tabs, group, "Resumen", null);
        Tab(tabs, group, "AGPL-3.0", LicenseTexts.Agpl);
        Tab(tabs, group, "Swiss Ephemeris", LicenseTexts.SwissEphemeris);
        Tab(tabs, group, "Otros componentes", LicenseTexts.Others);

        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 10);
        layout.AddChild(tabs);
        layout.AddChild(new HSeparator());
        layout.AddChild(_summary);
        layout.AddChild(_text);
        AddChild(layout);
    }

    /// <summary>Abre la ventana por el resumen.</summary>
    public void Open()
    {
        _summaryButton.ButtonPressed = true;
        PopupCentered(DialogSize);
    }

    private Button Tab(HBoxContainer tabs, ButtonGroup group, string title, Func<string>? load)
    {
        var button = new Button
        {
            Text = title,
            ToggleMode = true,
            ButtonGroup = group,
            FocusMode = Control.FocusModeEnum.None,
        };
        string? text = null;
        button.Toggled += pressed =>
        {
            if (!pressed) return;
            _summary.Visible = load is null;
            _text.Visible = load is not null;
            if (load is null) return;
            _text.Text = text ??= load();
            _text.ScrollToLine(0);
        };
        tabs.AddChild(button);
        return button;
    }

    private static Control BuildSummary()
    {
        var rows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rows.AddThemeConstantOverride("separation", 4);

        Paragraph(rows, "Versión " + ProjectSettings.GetSetting("application/config/version").AsString());
        Paragraph(rows, "Astrología técnica: posiciones, casas, aspectos, tránsitos, ciclos y eclipses.");
        Paragraph(rows, "Copyright © 2026 MonshouNoMarth");
        Heading(rows, "Licencia");
        Paragraph(rows, "Software libre bajo la GNU Affero General Public License, versión 3. Puedes usarlo, estudiarlo, " +
                        "modificarlo y redistribuirlo en las condiciones de esa licencia. Se entrega sin ninguna garantía.");
        Link(rows, "Código fuente", SourceUrl);
        Heading(rows, "Cálculo");
        Link(rows, "Swiss Ephemeris (Astrodienst AG) · AGPL", "https://www.astro.com/swisseph/");
        Link(rows, "SwissEphNet (Yan Grenier) · GPL 2 o posterior", "https://github.com/ygrenier/SwissEphNet");
        Heading(rows, "Datos geográficos");
        Link(rows, "Localidades: GeoNames", "https://www.geonames.org");
        Link(rows, "Licencia de GeoNames: Creative Commons Attribution 4.0", "https://creativecommons.org/licenses/by/4.0/");
        Paragraph(rows, "Los datos de GeoNames se han filtrado y convertido a otro formato.");
        Link(rows, "Costas y fronteras: Natural Earth · dominio público", "https://www.naturalearthdata.com");
        Link(rows, "Nombres de países: Unicode CLDR · Unicode License", "https://www.unicode.org/license.txt");
        Link(rows, "Zonas horarias: base de datos IANA · dominio público", "https://www.iana.org/time-zones");
        Heading(rows, "Motor y bibliotecas");
        Link(rows, "Godot Engine · MIT", "https://godotengine.org/license/");
        Paragraph(rows, ".NET y Microsoft.Data.Sqlite · MIT.  SQLitePCLRaw · Apache 2.0.  SQLite · dominio público.");

        Link(rows, "Letra: JetBrains Mono · SIL OFL 1.1", "https://www.jetbrains.com/lp/mono/");
        Link(rows, "Símbolos: Noto Sans (subconjunto) · SIL OFL 1.1", "https://github.com/notofonts/symbols");

        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        scroll.AddChild(rows);
        return scroll;
    }

    private static void Heading(VBoxContainer rows, string text) =>
        rows.AddChild(new Label
        {
            Text = text,
            ThemeTypeVariation = "DimLabel",
            CustomMinimumSize = new Vector2(0, 30),
            VerticalAlignment = VerticalAlignment.Bottom,
        });

    private static void Paragraph(VBoxContainer rows, string text) =>
        rows.AddChild(new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart });

    /// <summary>Enlace que se abre en el navegador; el aviso muestra la dirección.</summary>
    private static void Link(VBoxContainer rows, string text, string url) =>
        rows.AddChild(new LinkButton
        {
            Text = text,
            Uri = url,
            TooltipText = url,
            Underline = LinkButton.UnderlineMode.OnHover,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
            FocusMode = Control.FocusModeEnum.None,
        });
}
