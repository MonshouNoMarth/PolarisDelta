using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Cycles;

/// <summary>
/// Vista Ciclos de Tránsitos y de Mundial: selección de cuerpos en tránsito y puntos natales (del Sol a Plutón),
/// aspectos y rango de fechas; lista los instantes exactos (<see cref="CycleTable2D"/>) y los sitúa en un mapa por
/// par (<see cref="CycleMap2D"/>). Elegir un evento mueve el tiempo de la rueda a ese instante.
/// Opcionalmente añade las estaciones que tocan el aspecto sin cruzarlo (orbe de 1° a 3°).
/// Con <see cref="Mundane"/> no hay puntos natales: se buscan todos los pares entre los cuerpos elegidos
/// (conjunciones mayores y ciclos planetarios) y se ofrecen las preselecciones de <see cref="MundaneCyclePreset"/>.
/// </summary>
/// <remarks>
/// La búsqueda corre en un hilo de fondo (<see cref="CycleSearchJob"/>). <see cref="Poll"/> se llama por frame desde
/// <see cref="MainView"/>: lee estado y progreso, mueve el cursor del mapa y marca el evento siguiente sin asignar.
/// Al terminar una búsqueda se preparan tabla y mapa una sola vez.
/// </remarks>
public partial class CyclesPanel : VBoxContainer
{
    private static readonly CelestialBody[] Bodies = CelestialBodies.Planets;

    private static readonly AspectType[] AspectTypes =
        [AspectType.Conjunction, AspectType.Sextile, AspectType.Square, AspectType.Trine, AspectType.Opposition];

    private static readonly string[] DateFormats = ["yyyy-MM-dd", "yyyy-MM", "yyyy", "dd/MM/yyyy"];

    private readonly Button[] _transitButtons = new Button[Bodies.Length];
    private readonly Button[] _natalButtons = new Button[Bodies.Length];
    private readonly Button[] _aspectButtons = new Button[AspectTypes.Length];
    private readonly Button[] _angleButtons = new Button[2];
    private OptionButton _ingress = null!;
    private OptionButton _stations = null!;
    private Button _transitPairs = null!;
    private LineEdit _from = null!;
    private LineEdit _to = null!;
    private Button _search = null!;
    private ProgressBar _progress = null!;
    private Label _title = null!;
    private Label _summary = null!;
    private CycleTable2D _table = null!;
    private CycleMap2D _map = null!;

    private CycleSearchJob? _job;
    private CycleSearchResult? _result;
    private CycleSearchState _shownState = CycleSearchState.Idle;
    private EphemerisService? _ephemeris;
    private double? _natalJd;
    private GeoLocation? _natalLocation;
    private ZodiacSettings _zodiac = ZodiacSettings.Tropical;
    private string _chartName = string.Empty;
    private bool _rangeSet;

    /// <summary>Ciclos mundiales: sin carta natal, todos los pares entre los cuerpos elegidos. Se fija en la escena.</summary>
    [Export]
    public bool Mundane { get; set; }

    /// <summary>El usuario eligió un evento: instante exacto (día juliano UT) al que mover el tiempo.</summary>
    public event Action<double>? EventChosen;

    public int DrawCount => _table.DrawCount + _map.DrawCount;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);

        _title = new Label { ThemeTypeVariation = "DimLabel", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        AddChild(_title);

        if (Mundane) AddChild(PresetRow());
        AddChild(BodyRow(Mundane ? "Cuerpos" : "Tránsito", _transitButtons, CelestialBody.Jupiter,
            out HBoxContainer transitRow));
        _transitPairs = new Button
        {
            Text = "+ entre sí",
            ToggleMode = true,
            ButtonPressed = Mundane,
            Visible = !Mundane,
            FocusMode = FocusModeEnum.None,
            TooltipText = "Incluye los ciclos entre los cuerpos en tránsito (p. ej. Júpiter–Saturno).",
        };
        transitRow.AddChild(_transitPairs);
        if (Mundane)
        {
            _ingress = IngressSelector();
            transitRow.AddChild(_ingress);
        }
        if (!Mundane)
        {
            AddChild(BodyRow("Natal", _natalButtons, CelestialBody.Sun, out HBoxContainer natalRow));
            _angleButtons[0] = Toggle("AC", "Ascendente natal", false);
            _angleButtons[1] = Toggle("MC", "Medio Cielo natal", false);
            natalRow.AddChild(_angleButtons[0]);
            natalRow.AddChild(_angleButtons[1]);
        }

        var aspectRow = new HBoxContainer();
        aspectRow.AddChild(RowLabel("Aspectos"));
        for (int i = 0; i < AspectTypes.Length; i++)
        {
            bool on = !Mundane || Array.IndexOf(MundaneCyclePreset.SlowCycles.Aspects, AspectTypes[i]) >= 0;
            _aspectButtons[i] = Toggle(AstroText.AspectGlyph(AspectTypes[i]), AstroText.Aspect(AspectTypes[i]), on);
            aspectRow.AddChild(_aspectButtons[i]);
        }

        aspectRow.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });
        aspectRow.AddChild(new Label { Text = "Desde", ThemeTypeVariation = "DimLabel" });
        _from = DateField();
        aspectRow.AddChild(_from);
        aspectRow.AddChild(new Label { Text = "Hasta", ThemeTypeVariation = "DimLabel" });
        _to = DateField();
        aspectRow.AddChild(_to);
        _stations = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            FitToLongestItem = false,
            CustomMinimumSize = new Vector2(86, 0),
            TooltipText = "Estaciones que se acercan al aspecto sin llegar a cruzarlo, dentro del orbe elegido.",
        };
        _stations.AddItem("Sin est.", 0);
        _stations.AddItem("Est. 1°", 1);
        _stations.AddItem("Est. 2°", 2);
        _stations.AddItem("Est. 3°", 3);
        aspectRow.AddChild(_stations);
        aspectRow.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _progress = new ProgressBar
        {
            CustomMinimumSize = new Vector2(90, 0), MinValue = 0, MaxValue = 1, Step = 0, ShowPercentage = false,
            Visible = false, SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        aspectRow.AddChild(_progress);
        _search = new Button { Text = "Buscar", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(92, 0) };
        _search.Pressed += OnSearchPressed;
        aspectRow.AddChild(_search);
        AddChild(aspectRow);
        _from.TextSubmitted += _ => StartSearch();
        _to.TextSubmitted += _ => StartSearch();

        _summary = new Label
        {
            ThemeTypeVariation = "DimLabel", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Text = "Elige cuerpos, aspectos y rango (fechas UT) y pulsa Buscar.",
        };
        AddChild(_summary);

        _table = new CycleTable2D { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.4f };
        AddChild(_table);
        _table.RowChosen += OnRowChosen;
        _map = new CycleMap2D { SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 180) };
        AddChild(_map);
        _map.EventChosen += OnMapChosen;
    }

    public override void _ExitTree()
    {
        _job?.Dispose();
        _job = null;
    }

    /// <summary>
    /// Contexto de la búsqueda (acción del usuario). Si cambia el zodiaco o la carta y ya había resultados, se
    /// repite la búsqueda: respecto a puntos natales los instantes dependen de ambos.
    /// </summary>
    public void Configure(EphemerisService? ephemeris, double? natalJd, GeoLocation? natalLocation,
        ZodiacSettings zodiac, string chartName, double currentJd)
    {
        bool changed = natalJd != _natalJd || zodiac != _zodiac || !SameLocation(natalLocation, _natalLocation);
        _ephemeris = ephemeris;
        _natalJd = natalJd;
        _natalLocation = natalLocation;
        _zodiac = zodiac;
        _chartName = chartName;
        if (!_rangeSet)
        {
            // Tránsitos: 5 años desde el actual. Mundial: ±20 años, un ciclo Júpiter–Saturno completo a cada lado.
            JulianDate.FromJulianDay(currentJd, out int year, out _, out _, out _, out _, out _);
            int from = Mundane ? Math.Max(year - 20, 1201) : year;
            int to = Mundane ? Math.Min(year + 20, 2399) : year + 5;
            _from.Text = from.ToString("D4", CultureInfo.InvariantCulture) + "-01-01";
            _to.Text = to.ToString("D4", CultureInfo.InvariantCulture) + "-01-01";
            _rangeSet = true;
        }

        _title.Text = (Mundane
                          ? "CICLOS MUNDIALES · pares entre los cuerpos elegidos e ingresiones   "
                          : "CICLOS · tránsitos sobre " + chartName + "   ") +
                      AstroText.Zodiac(zodiac) + " · geocéntrico · instantes en UT";
        if (!Mundane)
        {
            // Sin lugar (carta con hora desconocida) no hay ASC/MC natales que buscar.
            foreach (Button angle in _angleButtons)
            {
                angle.Disabled = natalLocation is null;
                if (natalLocation is null) angle.ButtonPressed = false;
            }
        }

        if (changed && _result is not null) StartSearch();
    }

    /// <summary>Por frame: estado de la búsqueda, cursor del mapa y evento siguiente. Sin asignaciones salvo al
    /// recibir un resultado nuevo.</summary>
    public void Poll(double currentJd)
    {
        if (_job is not null)
        {
            CycleSearchState state = _job.State;
            if (state == CycleSearchState.Running) _progress.Value = _job.Progress;
            if (state != _shownState) OnStateChanged(state);
        }

        _map.SetCursor(currentJd);
        _table.SetCurrent(FirstAfter(currentJd));
    }

    public void Redraw()
    {
        _table.QueueRedraw();
        _map.QueueRedraw();
    }

    /// <summary>Búsqueda síncrona para la verificación por línea de comandos y las capturas.</summary>
    /// <remarks>Marca también las referencias fijas (ASC/MC natales en Tránsitos, ingresiones cardinales en Mundial)
    /// para que tabla y mapa las recorran.</remarks>
    internal void SearchNowForVerification(bool transitPairs)
    {
        _transitPairs.ButtonPressed = Mundane || transitPairs;
        _stations.Select(_stations.GetItemIndex(1));
        if (Mundane)
        {
            _ingress.Select(_ingress.GetItemIndex((int)IngressPoints.Cardinal));
        }
        else
        {
            _angleButtons[0].ButtonPressed = !_angleButtons[0].Disabled;
            _angleButtons[1].ButtonPressed = !_angleButtons[1].Disabled;
        }

        if (_ephemeris is null)
        {
            GD.PushError("Ciclos: Swiss Ephemeris no está inicializado.");
            return;
        }

        if (BuildQuery(out string? error) is not CycleQuery query)
        {
            GD.PushError("Ciclos: " + error);
            return;
        }

        try
        {
            ShowResult(new CycleSearch(_ephemeris).Run(query));
        }
        catch (Exception ex) when (ex is EphemerisException or ArgumentException)
        {
            ShowError(ex.Message);
        }
    }

    /// <summary>Elige el primer evento posterior a <paramref name="jd"/> (capturas por línea de comandos).</summary>
    internal void ChooseNextForVerification(double jd)
    {
        int index = FirstAfter(jd);
        if (index < 0) return;
        _table.Select(index);
        OnRowChosen(index);
    }

    private void OnSearchPressed()
    {
        if (_job?.State == CycleSearchState.Running)
        {
            _job.Cancel();
            return;
        }

        StartSearch();
    }

    private void StartSearch()
    {
        if (_ephemeris is null)
        {
            ShowError("Swiss Ephemeris no está inicializado.");
            return;
        }

        if (BuildQuery(out string? error) is not CycleQuery query)
        {
            ShowError(error!);
            return;
        }

        _job ??= new CycleSearchJob(_ephemeris);
        _job.Start(query);
        _summary.Text = "Buscando " + query.PairCount + " pares…";
        _summary.RemoveThemeColorOverride("font_color");
        OnStateChanged(CycleSearchState.Running);
    }

    private CycleQuery? BuildQuery(out string? error)
    {
        if (!TryParseDate(_from.Text, out double start) || !TryParseDate(_to.Text, out double end))
        {
            error = "Fecha no válida. Formato: AAAA-MM-DD (UT).";
            return null;
        }

        var query = new CycleQuery
        {
            TransitBodies = Selected(_transitButtons),
            NatalBodies = Mundane ? [] : Selected(_natalButtons),
            NatalAngles = Mundane ? [] : SelectedAngles(),
            NatalJulianDayUt = Mundane ? null : _natalJd,
            NatalLocation = Mundane ? null : _natalLocation,
            Ingresses = Mundane ? SelectedIngresses() : IngressPoints.None,
            IncludeTransitPairs = Mundane || _transitPairs.ButtonPressed,
            StationOrb = _stations.GetSelectedId(),
            Aspects = SelectedAspects(),
            StartJd = start,
            EndJd = end,
            Zodiac = _zodiac,
        };
        error = Mundane && query.TransitBodies.Length < 2 && query.Ingresses == IngressPoints.None
            ? "Elige al menos dos cuerpos o las ingresiones."
            : query.Validate();
        return error is null ? query : null;
    }

    private void OnStateChanged(CycleSearchState state)
    {
        _shownState = state;
        bool running = state == CycleSearchState.Running;
        _search.Text = running ? "Cancelar" : "Buscar";
        _progress.Visible = running;
        if (running) _progress.Value = 0;
        switch (state)
        {
            case CycleSearchState.Completed when _job?.Result is CycleSearchResult result:
                ShowResult(result);
                break;
            case CycleSearchState.Failed:
                ShowError(_job?.Error ?? "Error desconocido.");
                break;
            case CycleSearchState.Cancelled:
                _summary.Text = "Búsqueda cancelada.";
                break;
        }
    }

    private void ShowResult(CycleSearchResult result)
    {
        _result = result;
        _table.SetEvents(result.Events);
        _map.SetResult(result);
        _summary.RemoveThemeColorOverride("font_color");
        CycleQuery q = result.Query;
        string text = q.PairCount + " pares · " + result.Events.Length.ToString("N0", Es) + " eventos · " +
                      result.SeriesCount.ToString("N0", Es) + " series, " + result.RepeatedSeriesCount.ToString("N0", Es) +
                      " repetidas por retrogradación · " +
                      (q.StationOrb > 0 ? result.StationCount.ToString("N0", Es) + " estaciones sin cruce · " : "") +
                      "máx |fase − θ| " +
                      result.MaxResidualArcsec.ToString("0.0000", Es) + "\" · " +
                      result.Elapsed.TotalSeconds.ToString("0.0", Es) + " s";
        if (result.Truncated && result.Events.Length > 0)
        {
            Span<char> date = stackalloc char[20];
            CharFormat.WriteDateTime(result.Events[^1].JulianDayUt, date);
            text += " · mostrando los primeros " + CycleSearch.MaxEvents.ToString("N0", Es) + " (hasta " +
                    new string(date[..10]) + ")";
        }

        _summary.Text = text;
    }

    private void ShowError(string message)
    {
        _summary.Text = message;
        _summary.AddThemeColorOverride("font_color", InstrumentTheme.Error);
    }

    private void OnRowChosen(int index)
    {
        _map.Select(index);
        EventChosen?.Invoke(EventsOrEmpty()[index].JulianDayUt);
    }

    private void OnMapChosen(int index)
    {
        _table.Select(index);
        EventChosen?.Invoke(EventsOrEmpty()[index].JulianDayUt);
    }

    private CycleEvent[] EventsOrEmpty() => _result?.Events ?? [];

    /// <summary>Eventos del último resultado (para exportar); vacío si no hay búsqueda.</summary>
    internal CycleEvent[] Events => EventsOrEmpty();

    /// <summary>Índice del primer evento en o después de <paramref name="jd"/> (búsqueda binaria, sin asignar).</summary>
    private int FirstAfter(double jd)
    {
        CycleEvent[] events = _result?.Events ?? [];
        int lo = 0;
        int hi = events.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >>> 1;
            if (events[mid].JulianDayUt < jd) lo = mid + 1;
            else hi = mid;
        }

        return lo < events.Length ? lo : -1;
    }

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    private HBoxContainer BodyRow(string label, Button[] buttons, CelestialBody firstSelected, out HBoxContainer row)
    {
        row = new HBoxContainer();
        row.AddChild(RowLabel(label));
        for (int i = 0; i < Bodies.Length; i++)
        {
            buttons[i] = Toggle(AstroText.BodyGlyph(Bodies[i]), AstroText.Body(Bodies[i]), Bodies[i] >= firstSelected);
            row.AddChild(buttons[i]);
        }

        row.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
        var all = new Button { Text = "Todos", FocusMode = FocusModeEnum.None };
        all.Pressed += () => SetAll(buttons, true);
        row.AddChild(all);
        var none = new Button { Text = "Ninguno", FocusMode = FocusModeEnum.None };
        none.Pressed += () => SetAll(buttons, false);
        row.AddChild(none);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(6, 0) });
        return row;
    }

    /// <summary>Preselecciones de Mundial: marcan cuerpos y aspectos y lanzan la búsqueda.</summary>
    private HBoxContainer PresetRow()
    {
        var row = new HBoxContainer();
        row.AddChild(RowLabel("Preselección"));
        foreach (MundaneCyclePreset preset in MundaneCyclePreset.All)
        {
            var button = new Button { Text = preset.Name, TooltipText = preset.Description, FocusMode = FocusModeEnum.None };
            button.Pressed += () => ApplyPreset(preset);
            row.AddChild(button);
        }

        return row;
    }

    /// <summary>Selector de ingresiones de cada cuerpo elegido (id = <see cref="IngressPoints"/>).</summary>
    private OptionButton IngressSelector()
    {
        var option = new OptionButton
        {
            FocusMode = FocusModeEnum.None,
            TooltipText = "Ingresiones: cruces del comienzo de signo por cada cuerpo elegido (en sideral, del " +
                          "zodiaco sideral).",
        };
        option.AddItem("Sin ingr.", (int)IngressPoints.None);
        option.AddItem("Ingr. card.", (int)IngressPoints.Cardinal);
        option.AddItem("Ingr. signos", (int)IngressPoints.AllSigns);
        return option;
    }

    private IngressPoints SelectedIngresses() => (IngressPoints)_ingress.GetSelectedId();

    private ChartAngle[] SelectedAngles()
    {
        var list = new List<ChartAngle>(2);
        if (_angleButtons[0].ButtonPressed) list.Add(ChartAngle.Ascendant);
        if (_angleButtons[1].ButtonPressed) list.Add(ChartAngle.Midheaven);
        return list.ToArray();
    }

    private static bool SameLocation(GeoLocation? a, GeoLocation? b) =>
        a.HasValue == b.HasValue && (!a.HasValue ||
                                     (a.Value.Latitude == b!.Value.Latitude && a.Value.Longitude == b.Value.Longitude));

    private void ApplyPreset(MundaneCyclePreset preset)
    {
        for (int i = 0; i < Bodies.Length; i++)
            _transitButtons[i].ButtonPressed = Array.IndexOf(preset.Bodies, Bodies[i]) >= 0;
        // Una preselección sin aspectos (solo ingresiones) conserva los aspectos marcados.
        if (preset.Aspects.Length > 0)
            for (int i = 0; i < AspectTypes.Length; i++)
                _aspectButtons[i].ButtonPressed = Array.IndexOf(preset.Aspects, AspectTypes[i]) >= 0;
        _ingress.Select(_ingress.GetItemIndex((int)preset.Ingresses));
        StartSearch();
    }

    private static Label RowLabel(string text) =>
        new() { Text = text, ThemeTypeVariation = "DimLabel", CustomMinimumSize = new Vector2(78, 0) };

    private static Button Toggle(string text, string tooltip, bool pressed) => new()
    {
        Text = text,
        TooltipText = tooltip,
        ToggleMode = true,
        ButtonPressed = pressed,
        FocusMode = FocusModeEnum.None,
        CustomMinimumSize = new Vector2(34, 0),
    };

    private static LineEdit DateField() => new()
    {
        CustomMinimumSize = new Vector2(112, 0),
        PlaceholderText = "AAAA-MM-DD",
        TooltipText = "Fecha UT (AAAA-MM-DD). Rango máximo: 200 años dentro de 1201–2399.",
    };

    private static void SetAll(Button[] buttons, bool pressed)
    {
        foreach (Button b in buttons) b.ButtonPressed = pressed;
    }

    private static CelestialBody[] Selected(Button[] buttons)
    {
        var list = new List<CelestialBody>();
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i].ButtonPressed) list.Add(Bodies[i]);
        return list.ToArray();
    }

    private AspectType[] SelectedAspects()
    {
        var list = new List<AspectType>();
        for (int i = 0; i < _aspectButtons.Length; i++)
            if (_aspectButtons[i].ButtonPressed) list.Add(AspectTypes[i]);
        return list.ToArray();
    }

    private static bool TryParseDate(string text, out double jd)
    {
        if (DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime d))
        {
            jd = JulianDate.ToJulianDay(d.Year, d.Month, d.Day, 0);
            return true;
        }

        jd = double.NaN;
        return false;
    }
}
