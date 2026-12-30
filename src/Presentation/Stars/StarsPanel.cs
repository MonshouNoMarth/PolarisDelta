using System;
using System.Globalization;
using System.IO;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Stars;

/// <summary>
/// Vista «Estrellas»: todas las estrellas fijas del catálogo de Swiss Ephemeris (<c>sefstars.txt</c>) con su posición en
/// el zodiaco elegido y las conjunciones con la carta (<see cref="StarTable2D"/>). Orden por longitud, magnitud o
/// nombre, búsqueda por nombre o designación y filtro «solo conjunciones».
/// </summary>
/// <remarks>
/// Las posiciones se calculan en un hilo de fondo (<see cref="FixedStarSkyWorker"/>, ~0,1–0,3 s para el catálogo
/// completo) cuando el instante se queda quieto <see cref="StableFrames"/> frames: al reproducir, la lista conserva las
/// del último cálculo (las estrellas se mueven &lt; 1" al día) y la cabecera lo indica. <see cref="Poll"/> se llama por
/// frame desde <see cref="MainView"/> y no asigna.
/// </remarks>
public partial class StarsPanel : VBoxContainer
{
    private const int StableFrames = 12;
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    private Label _title = null!;
    private Button _byLongitude = null!;
    private Button _byMagnitude = null!;
    private Button _byName = null!;
    private Button _conjunctionsOnly = null!;
    private LineEdit _search = null!;
    private Label _detail = null!;
    private StarTable2D _table = null!;

    private FixedStarCatalog? _catalog;
    private FixedStarSkyWorker? _worker;
    private FixedStarSkyWorker? _birthWorker;
    private ChartFrame? _natal;
    private FixedStarSky? _birthSky;
    private double _birthJd = double.NaN;
    private ZodiacSettings _birthZodiac;
    private FixedStarSky? _sky;
    private ZodiacSettings _zodiac = ZodiacSettings.Tropical;
    private double _requestedJd = double.NaN;
    private ZodiacSettings _requestedZodiac;
    private double _lastJd = double.NaN;
    private int _stableFrames;
    private string? _shownError;

    public int DrawCount => _table.DrawCount;

    /// <summary>Posiciones mostradas (para exportar); null hasta el primer cálculo.</summary>
    internal FixedStarSky? Sky => _sky;

    /// <summary>Posiciones en el instante natal (bi-rueda); null si no hay natal o aún no se han calculado.</summary>
    internal FixedStarSky? BirthSky => _natal is null ? null : _birthSky;

    /// <summary>Índices del catálogo de las filas visibles con el orden y los filtros actuales (para exportar).</summary>
    internal ReadOnlySpan<int> Rows => _table.Rows;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        _title = new Label { ThemeTypeVariation = "DimLabel", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        AddChild(_title);

        var row = new HBoxContainer();
        row.AddChild(new Label { Text = "Orden", ThemeTypeVariation = "DimLabel", CustomMinimumSize = new Vector2(52, 0) });
        var group = new ButtonGroup();
        _byLongitude = Segment("Longitud", "De 0° Aries a 360° en el zodiaco elegido.", group, StarSortOrder.Longitude);
        _byMagnitude = Segment("Magnitud", "De la más brillante a la más débil (magnitud visual V).", group,
            StarSortOrder.Magnitude);
        _byName = Segment("Nombre", "Alfabético por nombre tradicional o designación.", group, StarSortOrder.Name);
        _byLongitude.ButtonPressed = true;
        row.AddChild(_byLongitude);
        row.AddChild(_byMagnitude);
        row.AddChild(_byName);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });
        _conjunctionsOnly = new Button
        {
            Text = "☌ Solo conjunciones", ToggleMode = true, FocusMode = FocusModeEnum.None,
            TooltipText = "Solo las estrellas a 1° o menos de un cuerpo de la carta (o de la natal en tránsitos).",
        };
        _conjunctionsOnly.Toggled += on => _table.SetConjunctionsOnly(on);
        row.AddChild(_conjunctionsOnly);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });
        _search = new LineEdit
        {
            PlaceholderText = "Buscar nombre o designación", SizeFlagsHorizontal = SizeFlags.ExpandFill,
            ClearButtonEnabled = true, TooltipText = "Nombre tradicional, otros nombres o designación (alTau, α Tau, M31…).",
        };
        _search.TextChanged += OnSearchChanged;
        row.AddChild(_search);
        AddChild(row);

        _table = new StarTable2D { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(_table);
        _table.StarChosen += OnStarChosen;
        _detail = new Label
        {
            ThemeTypeVariation = "DimLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 40),
            Text = "Elige una estrella para ver sus nombres y su posición. Resaltadas: las cuatro Estrellas Reales de Persia.",
        };
        AddChild(_detail);
    }

    public override void _ExitTree()
    {
        _worker?.Dispose();
        _worker = null;
        _birthWorker?.Dispose();
        _birthWorker = null;
    }

    /// <summary>
    /// Contexto (acción del usuario): carga el catálogo la primera vez, y fija el zodiaco y las cartas con las que se
    /// buscan conjunciones (<paramref name="natal"/> solo en bi-rueda).
    /// </summary>
    public void Configure(EphemerisService? ephemeris, ZodiacSettings zodiac, ChartFrame? frame, ChartFrame? natal)
    {
        if (ephemeris is null)
        {
            ShowError("Swiss Ephemeris no está inicializado.");
            return;
        }

        if (_catalog is null)
        {
            try
            {
                _catalog = FixedStarCatalog.Load(Path.Combine(ephemeris.EphemerisDirectory, "sefstars.txt"));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
            {
                ShowError("No se pudo leer sefstars.txt: " + ex.Message);
                return;
            }

            _table.SetCatalog(_catalog);
            _worker = new FixedStarSkyWorker(ephemeris, _catalog);
            _birthWorker = new FixedStarSkyWorker(ephemeris, _catalog);
        }

        _zodiac = zodiac;
        _table.SetCharts(frame, natal);
        // Bi-rueda: estrellas en el instante natal para la conjunción natal propiamente dicha (columna «☌ n.nac»).
        _natal = natal;
        _detail.RemoveThemeColorOverride("font_color");
        _detail.Text = natal is null
            ? "Elige una estrella para ver sus nombres y su posición. Resaltadas: las cuatro Estrellas Reales de Persia."
            : "☌ tráns: estrellas del instante sobre los tránsitos · ☌ n.hoy: estrellas del instante sobre la natal · " +
              "☌ n.nac: estrellas del nacimiento sobre la natal (conjunción natal). Resaltadas: las Estrellas Reales.";
        if (natal is null)
        {
            _birthJd = double.NaN;
            _birthSky = null;
            _table.SetBirthSky(null);
        }
        else if (!natal.JulianDayUt.Equals(_birthJd) || _birthZodiac != zodiac)
        {
            _birthJd = natal.JulianDayUt;
            _birthZodiac = zodiac;
            _birthSky = null;
            _table.SetBirthSky(null);
            _birthWorker!.Request(_birthJd, zodiac);
        }

        _title.Text = "ESTRELLAS FIJAS · " + _catalog.Count.ToString("N0", Es) + " objetos de sefstars.txt · " +
                      AstroText.Zodiac(zodiac) + " · conjunción ≤ 1°";
        _stableFrames = StableFrames; // el primer cálculo no espera
    }

    /// <summary>Por frame: recoge posiciones nuevas, pide otras si el instante se ha detenido y actualiza la tabla.
    /// Sin asignaciones.</summary>
    public void Poll(double currentJd)
    {
        FixedStarSkyWorker? worker = _worker;
        if (worker is null) return;
        if (worker.TryTake(out FixedStarSky sky) && sky.Zodiac == _zodiac)
        {
            _sky = sky;
            _table.SetSky(sky);
        }

        if (_birthWorker is not null && _birthWorker.TryTake(out FixedStarSky birth) &&
            birth.JulianDayUt.Equals(_birthJd) && birth.Zodiac == _birthZodiac)
        {
            _birthSky = birth;
            _table.SetBirthSky(birth);
        }

        if (!currentJd.Equals(_lastJd))
        {
            _lastJd = currentJd;
            _stableFrames = 0;
        }
        else if (_stableFrames < StableFrames)
        {
            _stableFrames++;
        }

        bool current = _sky is not null && _sky.JulianDayUt.Equals(currentJd) && _sky.Zodiac == _zodiac;
        bool requested = _requestedJd.Equals(currentJd) && _requestedZodiac == _zodiac;
        if (!current && !requested && _stableFrames >= StableFrames)
        {
            _requestedJd = currentJd;
            _requestedZodiac = _zodiac;
            worker.Request(currentJd, _zodiac);
        }

        // Un error del cálculo se muestra una vez (la cadena ya existe: sin asignar).
        string? error = worker.LastError;
        if (error is not null && !ReferenceEquals(error, _shownError))
        {
            _shownError = error;
            ShowError(error);
        }

        _table.Update(currentJd);
    }

    public void Redraw() => _table.QueueRedraw();

    /// <summary>Cálculo síncrono (capturas, CSV y verificación GC; fuera de los frames medidos).</summary>
    internal void ComputeNowForVerification(double jd)
    {
        if (_worker is null) return;
        _sky = _worker.ComputeNow(jd, _zodiac);
        _requestedJd = jd;
        _requestedZodiac = _zodiac;
        _table.SetSky(_sky);
        if (_natal is not null && _birthWorker is not null)
        {
            _birthSky = _birthWorker.ComputeNow(_birthJd, _birthZodiac);
            _table.SetBirthSky(_birthSky);
        }
        _table.Update(jd);
    }

    /// <summary>Activa «Solo conjunciones» (capturas por línea de comandos).</summary>
    internal void ShowConjunctionsOnlyForVerification() => _conjunctionsOnly.ButtonPressed = true;

    private Button Segment(string text, string tooltip, ButtonGroup group, StarSortOrder order)
    {
        var button = new Button
        {
            Text = text, TooltipText = tooltip, ToggleMode = true, ButtonGroup = group, FocusMode = FocusModeEnum.None,
        };
        button.Pressed += () => _table.SetOrder(order);
        return button;
    }

    /// <summary>Filtro de texto (acción del usuario: asigna). Ignora mayúsculas y acentos.</summary>
    private void OnSearchChanged(string text)
    {
        if (_catalog is null) return;
        string query = text.Trim();
        if (query.Length == 0)
        {
            _table.SetTextFilter(null);
            return;
        }

        CompareInfo compare = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        var matches = new bool[_catalog.Count];
        for (int i = 0; i < matches.Length; i++)
        {
            FixedStarEntry e = _catalog[i];
            matches[i] = compare.IndexOf(e.Name, query, options) >= 0 ||
                         compare.IndexOf(e.AlternateNames, query, options) >= 0 ||
                         compare.IndexOf(e.Nomenclature, query, options) >= 0 ||
                         compare.IndexOf(AstroText.StarDesignation(e.Nomenclature), query, options) >= 0 ||
                         (e.IsRoyal && compare.IndexOf(AstroText.RoyalStar(e.RoyalIndex), query, options) >= 0);
        }

        _table.SetTextFilter(matches);
    }

    /// <summary>Detalle de la estrella elegida (acción del usuario: asigna).</summary>
    private void OnStarChosen(int index)
    {
        if (_catalog is null || _sky is null) return;
        FixedStarEntry e = _catalog[index];
        string designation = AstroText.StarDesignation(e.Nomenclature);
        string text = (e.Name.Length > 0 ? e.Name + " · " + designation : designation) +
                      (designation != e.Nomenclature ? " (" + e.Nomenclature + ")" : "");
        if (e.AlternateNames.Length > 0) text += " · también " + e.AlternateNames;
        text += " · magnitud V " + (double.IsNaN(e.Magnitude) ? "sin dato" : e.Magnitude.ToString("0.00", Es));
        double longitude = _sky.Longitudes[index];
        text += " · " + AstroText.ZodiacalShort(longitude) + " (" + longitude.ToString("0.0000", Es) + "°)";
        if (_natal is not null && _birthSky is { } birth && birth.Available[index])
            text += " · en el nacimiento " + AstroText.ZodiacalShort(birth.Longitudes[index]);
        if (e.IsRoyal)
            text += " · Estrella Real de Persia: guardián del " + AstroText.RoyalGuardian(e.RoyalIndex) + " (" +
                    AstroText.RoyalPersianName(e.RoyalIndex) + "), junto al " + AstroText.RoyalSeasonPoint(e.RoyalIndex) +
                    " hacia el 3000 a. C.";
        _detail.RemoveThemeColorOverride("font_color");
        _detail.Text = text;
    }

    private void ShowError(string message)
    {
        _detail.Text = message;
        _detail.AddThemeColorOverride("font_color", InstrumentTheme.Error);
    }
}
