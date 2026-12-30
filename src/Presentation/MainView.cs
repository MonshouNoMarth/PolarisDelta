using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Geo;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Mundane;
using PolarisDelta.Core.Storage;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.About;
using PolarisDelta.Presentation.Charts;
using PolarisDelta.Presentation.Cycles;
using PolarisDelta.Presentation.Eclipses;
using PolarisDelta.Presentation.Export;
using PolarisDelta.Presentation.Map;
using PolarisDelta.Presentation.Places;
using PolarisDelta.Presentation.Selection;
using PolarisDelta.Presentation.Stars;
using PolarisDelta.Presentation.Tables;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;
using PolarisDelta.Presentation.Wheel;

namespace PolarisDelta.Presentation;

/// <summary>
/// Escena raíz: navegación entre Mundana (Mundial / País / Ciudad) y Personal (Natal / Tránsitos / Revolución solar / Progresiones), selector
/// Tropical/Sideral, sistema de casas y control temporal (reproducción, pasos y <i>scrubbing</i>).
/// </summary>
/// <remarks>
/// <para>Las acciones del usuario (botones, cambio de módulo) pueden asignar memoria: construyen el
/// <see cref="StreamingSkyTimeline"/> y la carta natal. El bucle por frame (<see cref="_Process"/> y los
/// <c>_Draw</c> de la rueda y la tabla) solo evalúa el precálculo en buffers preasignados: 0 B por frame.</para>
/// <para>Verificación sin interfaz: <c>-- --verify-gc</c> recorre los módulos reproduciendo el tiempo y mide las
/// asignaciones del hilo principal por frame; <c>-- --screenshot=ruta.png [--module=transits] [--sidereal]</c>
/// guarda una captura.</para>
/// </remarks>
public partial class MainView : Control
{
    private const double MinJd = 2159358.5 + 61; // 1200-01-01 juliano + margen de ventana (ficheros sepl_12)
    private const double MaxJd = 2597641.5 - 61; // 2400-01-01 − margen
    private const double ScrubRangeDays = 30;

    private static readonly double[] SpeedDaysPerSecond = [1.0 / 1440, 1.0 / 144, 1.0 / 24, 0.25, 1, 7, 30];
    private static readonly string[] SpeedNames =
        ["1 min/s", "10 min/s", "1 h/s", "6 h/s", "1 día/s", "7 días/s", "30 días/s"];

    /// <summary>Índices de <see cref="SpeedDaysPerSecond"/> con nombre (velocidad inicial y verificación).</summary>
    internal const int SpeedHour = 2;
    internal const int SpeedDay = 4;
    internal const int SpeedWeek = 5;
    internal const int SpeedMonth = 6;

    // Ventana corta que se construye de forma síncrona al cambiar de módulo, lugar o fecha; la completa llega del
    // hilo de fondo. Con casas (muestreo de 2,5 min) un día; sin ellas, ocho.
    private const double QuickHalfSpanHouses = 1;
    private const double QuickHalfSpan = 8;

    /// <summary>Semiamplitud de la búsqueda de eclipses para el mapa y radio en que su resultado sigue valiendo.</summary>
    private const double EclipseSearchHalfSpan = 45;
    private const double EclipseNearDays = 15;

    private static readonly string[] DateFormats =
        ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd", "dd/MM/yyyy HH:mm", "dd/MM/yyyy"];

    /// <summary>Lugar por defecto hasta que carga el catálogo (o si falta): Madrid, GeoNames 3117735.</summary>
    private static readonly PlaceEntry DefaultCity =
        new(3117735, "Madrid", "ES", 40.4165, -3.70256, 3255944, "Europe/Madrid");

    /// <summary>Carta mostrada mientras no hay ninguna guardada (no se escribe en la base de datos).</summary>
    private static readonly SavedChart SampleChart = new(0, "Ejemplo (sin guardar)", new DateTime(1902, 3, 6, 21, 30, 0),
        "Europe/Madrid", "Madrid · España", "ES", 40.4165, -3.70256, 0, 3117735);

    private readonly ChartFrame _frame = new();
    private readonly ChartFrame _natalFrame = new();

    private ZodiacWheel2D _wheel = null!;
    private ChartTable2D _table = null!;
    private Label _status = null!;
    private Button _playButton = null!;
    private Button _playBackButton = null!;
    private readonly ChartSelection _selection = new();
    private HSlider _scrub = null!;
    private LineEdit _dateInput = null!;
    private OptionButton _speedOption = null!;
    private OptionButton _ayanamsaOption = null!;
    private OptionButton _houseOption = null!;
    private Button _tropicalButton = null!;
    private Button _siderealButton = null!;
    private Control[] _timeControls = [];
    private PlacePicker _countryPicker = null!;
    private PlacePicker _cityPicker = null!;
    private OptionButton _chartSelect = null!;
    private Button _editChart = null!;
    private Button _deleteChart = null!;
    private Label _placeInfo = null!;
    private Control[] _countryControls = [];
    private OptionButton _foundationSelect = null!;
    private FoundationLibrary? _foundations;
    private string? _foundationsError;
    private FoundationChart[] _countryFoundations = [];
    private FoundationChart? _foundation;
    private Control[] _cityControls = [];
    private Control[] _chartControls = [];
    private NatalChartDialog _chartDialog = null!;
    private ConfirmationDialog _deleteDialog = null!;
    private OptionButton _themeSelect = null!;
    private CyclesPanel _cycles = null!;
    private CyclesPanel _worldCycles = null!;
    private CyclesPanel _countryCycles = null!;
    private EclipsesPanel _eclipses = null!;
    private Button _viewEclipses = null!;
    private WorldMap2D _map = null!;
    private Button _viewMap = null!;
    private bool _showMap;
    private bool _mapLoaded;
    private double _verifyMapZoom = 1;

    // Astrocartografía: cielo geocéntrico propio (la carta de Ciudad es topocéntrica) y líneas preasignadas.
    private StreamingSkyTimeline? _mapStreaming;
    private readonly ChartFrame _mapFrame = new();
    private readonly AstroMapLines _astroLines = new();
    private double _mapShownJd = double.NaN;
    private EclipsePath? _eclipsePath;
    private Eclipse[] _nearEclipses = [];
    private double _eclipseSearchJd = double.NaN;
    private Button _viewChart = null!;
    private Button _viewCycles = null!;
    private Control[] _viewControls = [];
    private bool _showCycles;
    private bool _showWorldCycles;
    private bool _showCountryCycles;
    private bool _showEclipses;
    private StarsPanel _stars = null!;
    private Button _viewStars = null!;

    // Vista «Estrellas» (lista completa de sefstars.txt): común a todos los módulos; tapa a las demás vistas.
    private bool _showStars;

    private AppSettings _settings = null!;
    private PlaceCatalog? _catalog;
    private NatalChartStore? _store;
    private string? _storeError;
    private readonly List<SavedChart> _charts = [];
    private SavedChart _chart = SampleChart;
    private string _countryName = "España";
    private PlaceEntry _countryCapital = DefaultCity;
    private PlaceEntry _city = DefaultCity;
    private bool _statusIsError;
    private string? _shownStreamError;
    private FileDialog _exportDialog = null!;
    private AboutDialog _aboutDialog = null!;
    private bool _exportFolderSet;
    private Image? _pendingImage;
    private Core.Export.CsvTable? _pendingCsv;
    private string? _exportCsvPath;

    private AppModule _module = AppModule.World;
    private ZodiacMode _mode = ZodiacMode.Tropical;
    private Ayanamsa _ayanamsa = Ayanamsa.Lahiri;
    private HouseSystem _houseSystem = HouseSystem.Placidus;
    private StreamingSkyTimeline? _streaming;
    private Chart? _natal;

    private double _jd;
    private double _anchorJd;
    private double _shownJd = double.NaN;
    private bool _dirty = true;
    private bool _playing;
    private double _direction = 1;
    private int _speedIndex = SpeedHour;

    // Hora civil del lugar en la cabecera de la tabla: zona resuelta en las acciones del usuario y desfase UTC
    // refrescado desde el bucle por frame cuando el instante mostrado se aleja una hora (cambios de horario).
    private CivilZone? _localZone;
    private double _localOffsetFixed = double.NaN;
    private double _localOffsetJd = double.NaN;

    private GcVerifier? _verifier;
    private string? _screenshotPath;
    private int _frameCounter;

    public override void _Ready()
    {
        _settings = AppSettings.Load();
        Theme = InstrumentTheme.Build(_settings.Theme);
        _wheel = GetNode<ZodiacWheel2D>("%Wheel");
        _table = GetNode<ChartTable2D>("%Table");
        _status = GetNode<Label>("%Status");
        _playButton = GetNode<Button>("%Play");
        _scrub = GetNode<HSlider>("%Scrub");
        _dateInput = GetNode<LineEdit>("%DateInput");
        _speedOption = GetNode<OptionButton>("%Speed");
        _ayanamsaOption = GetNode<OptionButton>("%Ayanamsa");
        _houseOption = GetNode<OptionButton>("%HouseSystem");
        _tropicalButton = GetNode<Button>("%Tropical");
        _siderealButton = GetNode<Button>("%Sidereal");
        SetStatusColor(false);

        var modules = new ButtonGroup();
        BindModule("%World", AppModule.World, modules);
        BindModule("%Country", AppModule.Country, modules);
        BindModule("%City", AppModule.City, modules);
        BindModule("%Natal", AppModule.Natal, modules);
        BindModule("%Transits", AppModule.Transits, modules);
        BindModule("%SolarReturn", AppModule.SolarReturn, modules);
        BindModule("%Progressions", AppModule.Progressions, modules);

        var zodiac = new ButtonGroup();
        _tropicalButton.ButtonGroup = zodiac;
        _siderealButton.ButtonGroup = zodiac;
        _tropicalButton.ButtonPressed = true;
        _tropicalButton.Pressed += () => SetZodiacMode(ZodiacMode.Tropical);
        _siderealButton.Pressed += () => SetZodiacMode(ZodiacMode.Sidereal);

        foreach (Ayanamsa a in Enum.GetValues<Ayanamsa>())
            _ayanamsaOption.AddItem(AstroText.AyanamsaName(a), (int)a);
        _ayanamsaOption.Select(_ayanamsaOption.GetItemIndex((int)_ayanamsa));
        _ayanamsaOption.ItemSelected += index => SetAyanamsa((Ayanamsa)_ayanamsaOption.GetItemId((int)index));

        foreach (HouseSystem h in Enum.GetValues<HouseSystem>())
            _houseOption.AddItem(AstroText.HouseSystem(h), (int)h);
        _houseOption.Select(_houseOption.GetItemIndex((int)_houseSystem));
        _houseOption.ItemSelected += index => SetHouseSystem((HouseSystem)_houseOption.GetItemId((int)index));

        for (int i = 0; i < SpeedNames.Length; i++)
            _speedOption.AddItem(SpeedNames[i], i);
        _speedOption.Select(_speedIndex);
        _speedOption.ItemSelected += index => _speedIndex = (int)index;

        GetNode<Button>("%Now").Pressed += JumpToNow;
        GetNode<Button>("%BackDay").Pressed += () => Step(-1);
        GetNode<Button>("%BackHour").Pressed += () => Step(-1.0 / 24);
        GetNode<Button>("%ForwardHour").Pressed += () => Step(1.0 / 24);
        GetNode<Button>("%ForwardDay").Pressed += () => Step(1);
        GetNode<Button>("%Go").Pressed += JumpToInput;
        _dateInput.TextSubmitted += _ =>
        {
            JumpToInput();
            // Devuelve el teclado a los atajos de la carta.
            _dateInput.ReleaseFocus();
        };
        _playButton.Pressed += () => TogglePlay(1);
        _playBackButton = GetNode<Button>("%PlayBack");
        _playBackButton.Pressed += () => TogglePlay(-1);
        _scrub.MinValue = -ScrubRangeDays;
        _scrub.MaxValue = ScrubRangeDays;
        _scrub.Step = 0;
        _scrub.ValueChanged += OnScrub;
        _scrub.DragEnded += _ => UpdateDateInput();
        _timeControls =
        [
            GetNode<Control>("%Now"), GetNode<Control>("%BackDay"), GetNode<Control>("%BackHour"), _playBackButton,
            _playButton,
            GetNode<Control>("%ForwardHour"), GetNode<Control>("%ForwardDay"), _speedOption, _scrub, _dateInput,
            GetNode<Control>("%Go"),
        ];

        _wheel.Inner = _frame;
        _table.Frame = _frame;
        _wheel.Selection = _selection;
        _table.Selection = _selection;
        _wheel.TimeStepRequested += Step;
        SetupShortcutHints();
        SetupCyclesView();

        SetupThemeButtons();
        SetupExport();
        SetupAbout();
        SetupPlacesAndCharts();
        SetupSolarReturn();

        if (EphemerisHost.Service is not EphemerisService service)
        {
            _status.Text = EphemerisHost.InitializationError ?? "Swiss Ephemeris no está inicializado.";
            _status.AddThemeColorOverride("font_color", InstrumentTheme.Error);
            return;
        }

        _jd = Math.Clamp(service.UtcToJulianDayUt(DateTime.UtcNow), MinJd, MaxJd);
        _anchorJd = _jd;
        ParseCommandLine();
        if (_verifier is null) _ = LoadCatalogAsync();
        SetModule(_module);
        GetNode<Button>(ModuleNode(_module)).ButtonPressed = true;
        if (MapShown) ShowMapView();
        if (MapShown && _verifyMapZoom > 1) _map.SetView(_verifyMapZoom, _city.Latitude, _city.Longitude);
        bool capture = _screenshotPath is not null || _exportCsvPath is not null;
        if (capture && ActiveCycles() is CyclesPanel shown)
        {
            // Captura de la vista Ciclos: búsqueda síncrona y primer evento posterior al instante elegido.
            shown.SearchNowForVerification(transitPairs: false);
            shown.ChooseNextForVerification(_jd);
        }
        else if (capture && _stars.Visible)
        {
            _stars.ComputeNowForVerification(StarsJd());
        }
        else if (capture && _eclipses.Visible)
        {
            _eclipses.SearchNowForVerification();
            _eclipses.ChooseNextForVerification(_jd);
        }

        if (_verifier is not null) _verifier.Start(this);
    }

    public override void _Process(double delta)
    {
        _verifier?.BeginFrame();
        _frameCounter++;

        if (_playing && !IsFixed(_module))
        {
            _jd = Math.Clamp(_jd + _direction * SpeedDaysPerSecond[_speedIndex] * delta, MinJd, MaxJd);
            if (Math.Abs(_jd - _anchorJd) > ScrubRangeDays) _anchorJd = _jd;
            _scrub.SetValueNoSignal(_jd - _anchorJd);
        }

        if (IsFixed(_module))
        {
            if (_dirty)
            {
                _dirty = false;
                Redraw();
            }
        }
        else if (_streaming is not null && (_dirty || _jd != _shownJd))
        {
            ChartFrame? natal = IsBiWheel(_module) ? _natalFrame : null;
            bool progressed = ProgressionsShown;
            if (_streaming.TryEvaluate(SkyJd(), _mode, _frame, natal))
            {
                if (progressed)
                {
                    _progressions!.TryApplyAngles(_frame);
                    _table.RealJulianDayUt = _jd;
                }

                _shownJd = _jd;
                _dirty = false;
                RefreshLocalOffset();
                Redraw();
            }
            else
            {
                _verifier?.CountStall();
                // Un fallo del precálculo se muestra una vez (la cadena ya existe: sin asignar).
                string? error = _streaming.LastError;
                if (error is not null && !ReferenceEquals(error, _shownStreamError))
                {
                    _shownStreamError = error;
                    ShowError(error);
                }
            }
        }

        if (_mapStreaming is not null && _jd != _mapShownJd)
        {
            if (_mapStreaming.TryEvaluate(_jd, ZodiacMode.Tropical, _mapFrame))
            {
                _astroLines.Compute(_mapFrame, _city.Location);
                _map.SetLines(_astroLines);
                _mapShownJd = _jd;
            }
            else
            {
                _verifier?.CountStall();
            }
        }

        if (_cycles.Visible) _cycles.Poll(_jd);
        if (_worldCycles.Visible) _worldCycles.Poll(_jd);
        if (_countryCycles.Visible) _countryCycles.Poll(_jd);
        if (_eclipses.Visible) _eclipses.Poll(_jd);
        if (_stars.Visible) _stars.Poll(StarsJd());

        if (_screenshotPath is not null && _frameCounter == 45) SaveScreenshot();
        if (_exportCsvPath is not null && _frameCounter == 45) SaveCsvForVerification();
        _verifier?.EndFrame();
    }

    public override void _ExitTree()
    {
        _streaming?.Dispose();
        _streaming = null;
        StopAstroMap();
        _store?.Dispose();
        _store = null;
    }

    // ───────────────────────── Acciones del usuario (pueden asignar) ─────────────────────────

    internal void SetModule(AppModule module)
    {
        if (module != _module) _selection.Clear();
        _module = module;
        _playing = _playing && !IsFixed(module);
        UpdatePlayButtons();
        _streaming?.Dispose();
        _streaming = null;
        SetStatusColor(false);

        EphemerisService? service = EphemerisHost.Service;
        if (service is null) return;

        string? error = null;
        if (IsFixed(module) || IsBiWheel(module))
            error = RecalculateNatal();
        if (error is null && module == AppModule.SolarReturn)
            error = RecalculateSolarReturn();
        _progressions = null;
        if (error is null && module == AppModule.Progressions)
            error = PrepareProgressions();

        if (error is null && !IsFixed(module))
        {
            SkyTimelineOptions options = OptionsFor(module);
            _streaming = new StreamingSkyTimeline(service, options);
            _streaming.BuildNow(SkyJd(), QuickSpan(options));
        }

        bool transits = IsBiWheel(module);
        bool natal = module == AppModule.Natal;
        bool solar = module == AppModule.SolarReturn;
        // Revolución solar sobre la natal: bi-rueda con la carta fija fuera (casas y aspectos respecto de la natal).
        bool over = solar && _returnOverNatal;
        _wheel.Inner = natal || transits || over ? _natalFrame : solar ? _returnFrame : _frame;
        _wheel.Outer = transits ? _frame : over ? _returnFrame : null;
        _table.Frame = natal ? _natalFrame : solar ? _returnFrame : _frame;
        _table.Natal = transits || over ? _natalFrame : null;
        _table.OuterKind = over ? OuterChartKind.SolarReturn
            : module == AppModule.Progressions ? OuterChartKind.Progression : OuterChartKind.Transit;
        _table.RealJulianDayUt = ProgressionsShown ? _jd : double.NaN;
        _table.Title = TitleFor(module);
        _table.HouseSystemName = AstroText.HouseSystem(_houseSystem);
        foreach (Control c in _timeControls)
            SetEnabled(c, !IsFixed(module));
        _houseOption.Disabled = module == AppModule.World;
        UpdateContextBar();

        UpdateCyclesView();
        _status.Text = error ?? StatusFor(module);
        if (error is not null) SetStatusColor(true);
        _dirty = true;
        _shownJd = double.NaN;
        ResolveLocalZone();
        UpdateDateInput();
    }

    private static double QuickSpan(SkyTimelineOptions options) =>
        options.HouseLocation.HasValue || options.Topocentric.HasValue ? QuickHalfSpanHouses : QuickHalfSpan;

    private void SetZodiacMode(ZodiacMode mode)
    {
        if (_mode == mode) return;
        _mode = mode;
        if (_module is AppModule.SolarReturn or AppModule.Progressions)
        {
            // Las progresiones guardan el Sol y el medio cielo natales en el zodiaco de la carta. El retorno sideral es otro instante (la precesión lo retrasa ~20 min por año de edad): se busca de nuevo.
            SetModule(_module);
            return;
        }

        // El cielo en movimiento conmuta al instante (tropical − ayanamsa); la natal se recalcula.
        if ((_module == AppModule.Natal || IsBiWheel(_module)) && RecalculateNatal() is string error)
            ShowError(error);
        UpdateCyclesView();
        _dirty = true;
    }

    private void SetAyanamsa(Ayanamsa ayanamsa)
    {
        if (_ayanamsa == ayanamsa) return;
        _ayanamsa = ayanamsa;
        SetModule(_module);
    }

    private void SetHouseSystem(HouseSystem system)
    {
        if (_houseSystem == system) return;
        _houseSystem = system;
        SetModule(_module);
    }

    private string? RecalculateNatal()
    {
        if (EphemerisHost.Calculator is not ChartCalculator calculator) return "Swiss Ephemeris no está inicializado.";
        try
        {
            BirthData birth = NatalChart.ToBirthData();
            ZodiacSettings zodiac = CurrentZodiac();
            _natal = new PersonalModule(calculator).Natal(birth, _houseSystem, zodiac);
            double ayanamsa = zodiac.IsSidereal ? calculator.Ephemeris.GetAyanamsa(_natal.JulianDayUt, _ayanamsa) : 0;
            _natalFrame.CopyFrom(_natal, ayanamsa);
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or TimeZoneNotFoundException or InvalidTimeZoneException
                                       or EphemerisException)
        {
            _natal = null;
            return ex.Message;
        }
    }

    private void JumpToNow()
    {
        if (EphemerisHost.Service is not EphemerisService service) return;
        JumpTo(service.UtcToJulianDayUt(DateTime.UtcNow));
    }

    private void JumpToInput()
    {
        if (EphemerisHost.Service is not EphemerisService service) return;
        string text = _dateInput.Text.Trim();
        if (!DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime local))
        {
            ShowError("Fecha no válida. Formato: AAAA-MM-DD HH:mm (" + ZoneDescription() + ").");
            return;
        }

        try
        {
            // Con la zona «LMT» (hora local media de la carta) hace falta la longitud del lugar.
            DateTime utc = CivilTime.ToUtc(local, ZoneFor(_module), ZoneLongitude(), AmbiguousTimePolicy.PreferStandardTime);
            double jd = service.UtcToJulianDayUt(utc);
            if (jd < MinJd || jd > MaxJd)
            {
                ShowError("Fuera del rango de las efemérides instaladas (1200–2400).");
                return;
            }

            JumpTo(jd);
            _status.Text = StatusFor(_module);
            SetStatusColor(false);
        }
        catch (Exception ex) when (ex is ArgumentException or TimeZoneNotFoundException or InvalidTimeZoneException
                                       or EphemerisException)
        {
            ShowError(ex.Message);
        }
    }

    private void JumpTo(double jd)
    {
        _jd = Math.Clamp(jd, MinJd, MaxJd);
        _anchorJd = _jd;
        _scrub.SetValueNoSignal(0);
        if (_streaming is not null && !_streaming.Active.Covers(SkyJd()))
            _streaming.BuildNow(SkyJd(), QuickSpan(_streaming.Options));
        if (_mapStreaming is not null && !_mapStreaming.Active.Covers(_jd)) _mapStreaming.BuildNow(_jd, QuickHalfSpan);
        RefreshEclipsePath();
        _dirty = true;
        UpdateDateInput();
    }

    private void Step(double days)
    {
        if (IsFixed(_module)) return;
        _jd = Math.Clamp(_jd + days, MinJd, MaxJd);
        if (Math.Abs(_jd - _anchorJd) > ScrubRangeDays) _anchorJd = _jd;
        _scrub.SetValueNoSignal(_jd - _anchorJd);
        RefreshEclipsePath();
        UpdateDateInput();
    }

    /// <summary>
    /// «▶» y «◀»: reproducen hacia delante o hacia atrás; el botón del sentido en marcha pausa y el otro invierte.
    /// </summary>
    private void TogglePlay(double direction)
    {
        if (IsFixed(_module)) return;
        _playing = !_playing || direction != _direction;
        _direction = direction;
        UpdatePlayButtons();
        if (!_playing) RefreshEclipsePath();
        if (!_playing) UpdateDateInput();
    }

    private void UpdatePlayButtons()
    {
        _playButton.Text = _playing && _direction > 0 ? "❚❚" : "▶";
        _playBackButton.Text = _playing && _direction < 0 ? "❚❚" : "◀";
    }

    private void SetSpeed(int index)
    {
        _speedIndex = Math.Clamp(index, 0, SpeedNames.Length - 1);
        _speedOption.Select(_speedIndex);
    }

    /// <summary>Arrastre del deslizador: se ejecuta por frame mientras se arrastra (sin asignaciones).</summary>
    private void OnScrub(double offsetDays)
    {
        _jd = Math.Clamp(_anchorJd + offsetDays, MinJd, MaxJd);
    }

    private void UpdateDateInput()
    {
        if (IsFixed(_module))
        {
            _dateInput.Text = _module == AppModule.Natal ? BirthLocalText() : _returnLocalText;
            return;
        }

        JulianDate.FromJulianDay(_jd, out int y, out int mo, out int d, out int h, out int mi, out int s);
        var utc = new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc);
        // Misma zona que la cabecera de la tabla; si no se pudo resolver, UTC (y el aviso lo dice).
        double offset = LocalOffsetAt(utc);
        DateTime local = double.IsNaN(offset) ? utc : utc.AddSeconds(offset);
        _dateInput.Text = local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        _dateInput.PlaceholderText = "AAAA-MM-DD HH:mm";
        _dateInput.TooltipText = (double.IsNaN(offset) ? "Hora UTC (zona " + ZoneFor(_module) + " no disponible)"
            : char.ToUpperInvariant(ZoneDescription()[0]) + ZoneDescription()[1..]) + "\nIntro: ir a la fecha";
    }

    // ───────────────────────── Hora civil del lugar ─────────────────────────

    /// <summary>Texto de la zona del campo de fecha: «hora civil de Europe/Madrid» u «hora local media del lugar».</summary>
    private string ZoneDescription() => CivilTime.IsLocalMeanTime(ZoneFor(_module))
        ? "hora local media del lugar de la carta"
        : "hora civil de " + ZoneFor(_module);

    /// <summary>Longitud (grados este) del lugar cuya hora civil usa el módulo; solo importa con la zona «LMT».</summary>
    private double ZoneLongitude() => _module switch
    {
        AppModule.Country => _countryCapital.Longitude,
        AppModule.City => _city.Longitude,
        AppModule.SolarReturn when _returnRelocated => _city.Longitude,
        AppModule.Natal or AppModule.Transits or AppModule.SolarReturn or AppModule.Progressions => _chart.Longitude,
        _ => 0,
    };

    /// <summary>
    /// Resuelve la zona horaria del módulo (acción del usuario): hora local media como desfase fijo (longitud × 240 s)
    /// o zona IANA; si no existe, la tabla no muestra hora local.
    /// </summary>
    private void ResolveLocalZone()
    {
        string zone = ZoneFor(_module);
        _localZone = null;
        _localOffsetFixed = double.NaN;
        _localOffsetJd = double.NaN;
        if (CivilTime.IsLocalMeanTime(zone))
        {
            _localOffsetFixed = Math.Round(ZoneLongitude() * 240.0, MidpointRounding.AwayFromZero);
        }
        else if (_module != AppModule.World)
        {
            try
            {
                _localZone = CivilZone.Find(zone);
            }
            catch (TimeZoneNotFoundException ex)
            {
                GD.PushWarning("Zona horaria no disponible: " + zone + " (" + ex.Message + ")");
            }
        }

        // En Natal la tabla muestra el instante del nacimiento; en Revolución solar, el del retorno; en el resto, el
        // del cielo en movimiento.
        _table.LocalOffsetSeconds = _module == AppModule.World ? double.NaN : LocalOffsetAt(ChartJd());
    }

    /// <summary>Desfase UTC (segundos) de la zona del módulo en un instante; <c>NaN</c> si no hay zona.</summary>
    private double LocalOffsetAt(DateTime utc)
    {
        if (!double.IsNaN(_localOffsetFixed)) return _localOffsetFixed;
        if (_module == AppModule.World) return 0;
        return _localZone is null ? double.NaN : _localZone.OffsetAt(utc).TotalSeconds;
    }

    private double LocalOffsetAt(double jd)
    {
        JulianDate.FromJulianDay(jd, out int y, out int mo, out int d, out int h, out int mi, out int s);
        // Una carta que no se pudo calcular deja el instante a cero (año −4712): sin hora local.
        if (y is < 1 or > 9999) return double.NaN;
        return LocalOffsetAt(new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc));
    }

    /// <summary>
    /// Bucle por frame: vuelve a pedir el desfase a la zona cuando el instante mostrado se ha movido más de una hora
    /// desde la última consulta (un cambio de horario se refleja con, como mucho, una hora de tiempo simulado de
    /// retraso). Sin asignaciones.
    /// </summary>
    private void RefreshLocalOffset()
    {
        if (_localZone is null || IsFixed(_module)) return;
        if (Math.Abs(_jd - _localOffsetJd) < 1.0 / 24) return;
        _localOffsetJd = _jd;
        _table.LocalOffsetSeconds = LocalOffsetAt(_jd);
    }

    // ───────────────────────── Teclado ─────────────────────────

    /// <summary>
    /// Atajos de la carta. Llegan aquí solo las teclas que ningún control con foco ha usado (los campos de texto se
    /// quedan las suyas): Espacio reproduce o pausa; R invierte el sentido; ←/→ ±1 h (Mayús ±1 día, Ctrl ±1 min);
    /// Re Pág/Av Pág ±30 días; Inicio = ahora; +/− velocidad; 1–7 módulo; T zodiaco; Esc suelta el cuerpo fijado.
    /// </summary>
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true } key) return;
        if (key.AltPressed || key.MetaPressed) return;
        bool handled = true;
        switch (key.Keycode)
        {
            case Key.Space when !key.Echo:
                TogglePlay(_direction);
                break;
            case Key.R when !key.Echo && !key.CtrlPressed:
                if (_playing) TogglePlay(-_direction);
                else _direction = -_direction;
                break;
            case Key.Left:
                Step(-ArrowStep(key));
                break;
            case Key.Right:
                Step(ArrowStep(key));
                break;
            case Key.Pageup:
                Step(-30);
                break;
            case Key.Pagedown:
                Step(30);
                break;
            case Key.Home when !key.Echo:
                if (!IsFixed(_module)) JumpToNow();
                break;
            case Key.Plus or Key.KpAdd or Key.Equal:
                SetSpeed(_speedIndex + 1);
                break;
            case Key.Minus or Key.KpSubtract:
                SetSpeed(_speedIndex - 1);
                break;
            case >= Key.Key1 and <= Key.Key7 when !key.Echo && !key.CtrlPressed:
                var module = (AppModule)(key.Keycode - Key.Key1);
                GetNode<Button>(ModuleNode(module)).ButtonPressed = true;
                SetModule(module);
                break;
            case Key.T when !key.Echo && !key.CtrlPressed:
                bool sidereal = _mode == ZodiacMode.Tropical;
                (sidereal ? _siderealButton : _tropicalButton).ButtonPressed = true;
                SetZodiacMode(sidereal ? ZodiacMode.Sidereal : ZodiacMode.Tropical);
                break;
            case Key.Escape:
                _selection.Clear();
                break;
            default:
                handled = false;
                break;
        }

        if (handled) GetViewport().SetInputAsHandled();
    }

    private static double ArrowStep(InputEventKey key) =>
        key.CtrlPressed ? 1.0 / 1440 : key.ShiftPressed ? 1.0 : 1.0 / 24;

    /// <summary>Añade el atajo de teclado a los avisos de los botones.</summary>
    private void SetupShortcutHints()
    {
        Hint("%World", "Cielo geocéntrico sin casas", "1");
        Hint("%Country", "Cielo en la capital o carta fundacional del país", "2");
        Hint("%City", "Cielo topocéntrico en la ciudad", "3");
        Hint("%Natal", "Carta natal guardada", "4");
        Hint("%Transits", "Tránsitos sobre la carta natal", "5");
        Hint("%SolarReturn", "Revoluciones solar y lunar: carta del instante en que el Sol o la Luna vuelven a su longitud natal", "6");
        Hint("%Progressions", "Progresiones secundarias sobre la carta natal: un día de efemérides por año de vida", "7");
        Hint("%Tropical", "Zodiaco tropical", "T");
        Hint("%Sidereal", "Zodiaco sideral (ayanamsa a la derecha)", "T");
        Hint("%Now", "Ir al instante actual", "Inicio");
        Hint("%BackDay", "Un día atrás", "Mayús+←");
        Hint("%BackHour", "Una hora atrás", "←  ·  Ctrl+← un minuto  ·  Re Pág 30 días");
        Hint("%ForwardHour", "Una hora adelante", "→  ·  Ctrl+→ un minuto  ·  Av Pág 30 días");
        Hint("%ForwardDay", "Un día adelante", "Mayús+→");
        Hint("%Play", "Reproducir hacia delante / pausa", "Espacio  ·  R invierte el sentido");
        Hint("%PlayBack", "Reproducir hacia atrás / pausa", "R invierte el sentido");
        Hint("%Speed", "Velocidad de reproducción", "+ / −");
        _wheel.TooltipText = string.Empty;
    }

    private void Hint(string path, string text, string shortcut) =>
        GetNode<Control>(path).TooltipText = text + "\n[" + shortcut + "]";

    // ───────────────────────── Tema ─────────────────────────

    private void SetupThemeButtons()
    {
        _themeSelect = GetNode<OptionButton>("%ThemeSelect");
        _themeSelect.AddItem("Oscuro", (int)ThemeKind.Dark);
        _themeSelect.AddItem("Claro", (int)ThemeKind.Light);
        _themeSelect.AddItem("Noche", (int)ThemeKind.Night);
        _themeSelect.SetItemTooltip(0, "Oscuro neutro de alto contraste");
        _themeSelect.SetItemTooltip(1, "Claro, para entornos con mucha luz");
        _themeSelect.SetItemTooltip(2, "Noche: modo oscuro de fondo casi negro y tonos neutros");
        _themeSelect.Select(_themeSelect.GetItemIndex((int)InstrumentTheme.Kind));
        _themeSelect.ItemSelected += index => SetTheme((ThemeKind)_themeSelect.GetItemId((int)index), persist: true);
    }

    private void SetTheme(ThemeKind kind, bool persist)
    {
        Theme = InstrumentTheme.Build(kind);
        _themeSelect.Select(_themeSelect.GetItemIndex((int)kind));
        SetStatusColor(_statusIsError);
        _wheel?.RefreshAll();
        _table?.QueueRedraw();
        _cycles?.Redraw();
        _worldCycles?.Redraw();
        _countryCycles?.Redraw();
        _eclipses?.Redraw();
        _stars?.Redraw();
        _map?.Redraw();
        if (!persist) return;
        _settings.Theme = kind;
        _settings.Save();
    }

    // ───────────────────────── Exportación ─────────────────────────

    private const int ExportPng = 0;
    private const int ExportCsv = 1;

    private void SetupExport()
    {
        PopupMenu menu = GetNode<MenuButton>("%Export").GetPopup();
        menu.AddItem("Imagen PNG de la ventana…", ExportPng);
        menu.AddItem("Tabla CSV de la vista…", ExportCsv);
        menu.IdPressed += id => _ = ExportAsync((int)id);

        _exportDialog = new FileDialog
        {
            FileMode = FileDialog.FileModeEnum.SaveFile,
            Access = FileDialog.AccessEnum.Filesystem,
            Title = "Exportar",
            OkButtonText = "Guardar",
            CancelButtonText = "Cancelar",
        };
        AddChild(_exportDialog);
        _exportDialog.FileSelected += OnExportFileSelected;
        _exportDialog.Canceled += () =>
        {
            _pendingImage = null;
            _pendingCsv = null;
        };
    }

    /// <summary>Prepara el contenido (la imagen se toma dos frames después, ya sin el menú) y pide el fichero.</summary>
    private async Task ExportAsync(int kind)
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        string name = "polaris-" + ModuleSlug(_module) + "-" + ViewSlug() + "-" + stamp;
        if (kind == ExportPng)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            _pendingImage = GetViewport().GetTexture().GetImage();
            _pendingCsv = null;
            OpenExportDialog(name + ".png", "*.png ; Imagen PNG");
        }
        else
        {
            _pendingCsv = CurrentCsv();
            _pendingImage = null;
            OpenExportDialog(name + ".csv", "*.csv ; Tabla CSV");
        }
    }

    private void OpenExportDialog(string fileName, string filter)
    {
        _exportDialog.Filters = [filter];
        if (!_exportFolderSet)
        {
            // FileDialog empieza en la carpeta de trabajo del proceso; después conserva la última que elija el usuario.
            _exportFolderSet = true;
            string documents = OS.GetSystemDir(OS.SystemDir.Documents);
            _exportDialog.CurrentDir = Directory.Exists(documents)
                ? documents
                : System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
        }

        _exportDialog.CurrentFile = fileName;
        _exportDialog.PopupCentered(new Vector2I(900, 600));
    }

    private void OnExportFileSelected(string path)
    {
        try
        {
            if (_pendingImage is not null)
            {
                Error result = _pendingImage.SavePng(path);
                if (result != Error.Ok) throw new IOException(result.ToString());
            }
            else if (_pendingCsv is not null)
            {
                _pendingCsv.Save(path);
            }
            else
            {
                return;
            }

            _status.Text = "Exportado: " + path;
            SetStatusColor(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("No se pudo exportar a " + path + ": " + ex.Message);
        }
        finally
        {
            _pendingImage = null;
            _pendingCsv = null;
        }
    }

    /// <summary>Tabla de la vista visible: eventos de Ciclos, eclipses o la carta (posiciones, cúspides, aspectos…).</summary>
    private Core.Export.CsvTable CurrentCsv()
    {
        if (_showStars && _stars.Sky is Core.Stars.FixedStarSky sky)
            return CsvExport.Stars(sky, _stars.Rows, _table.Frame, _table.Natal, _stars.BirthSky);
        if (ActiveCycles() is CyclesPanel cycles) return CsvExport.Cycles(cycles.Events);
        if (EclipsesShown) return CsvExport.Eclipses(_eclipses.Results);
        ChartFrame frame = _table.Frame ?? _frame;
        return CsvExport.Chart(frame, _table.Natal);
    }

    private string ModuleSlug(AppModule module) => module switch
    {
        AppModule.World => "mundial",
        AppModule.Country => "pais",
        AppModule.City => "ciudad",
        AppModule.Natal => "natal",
        AppModule.SolarReturn => _returnLunar ? "revolucion-lunar" : "revolucion-solar",
        AppModule.Progressions => "progresiones",
        _ => "transitos",
    };

    private string ViewSlug() =>
        _showStars ? "estrellas" :
        ActiveCycles() is not null ? "ciclos" : EclipsesShown ? "eclipses" : MapShown ? "mapa" : "carta";

    // ───────────────────────── Acerca de ─────────────────────────

    private void SetupAbout()
    {
        _aboutDialog = new AboutDialog();
        AddChild(_aboutDialog);
        GetNode<Button>("%About").Pressed += _aboutDialog.Open;
    }

    // ───────────────────────── Lugares y cartas guardadas ─────────────────────────

    private void SetupPlacesAndCharts()
    {
        _countryPicker = GetNode<PlacePicker>("%CountryPicker");
        _cityPicker = GetNode<PlacePicker>("%CityPicker");
        _chartSelect = GetNode<OptionButton>("%ChartSelect");
        _editChart = GetNode<Button>("%EditChart");
        _deleteChart = GetNode<Button>("%DeleteChart");
        _placeInfo = GetNode<Label>("%PlaceInfo");
        _foundationSelect = GetNode<OptionButton>("%FoundationSelect");
        _countryControls =
            [GetNode<Control>("%CountryLabel"), _countryPicker, GetNode<Control>("%FoundationLabel"), _foundationSelect];
        _foundationSelect.ItemSelected += index => SelectFoundation(_foundationSelect.GetItemId((int)index));
        LoadFoundations();
        _cityControls = [GetNode<Control>("%CityLabel"), _cityPicker];
        _chartControls =
        [
            GetNode<Control>("%ChartLabel"), _chartSelect, GetNode<Control>("%NewChart"), _editChart, _deleteChart,
        ];

        _countryPicker.ShowValue(_countryName);
        _cityPicker.ShowValue(_city.Name + " · " + _countryName);
        _countryPicker.CountryChosen += OnCountryChosen;
        _cityPicker.PlaceChosen += OnCityChosen;

        _chartDialog = new NatalChartDialog();
        AddChild(_chartDialog);
        _chartDialog.Submitted += OnChartSubmitted;

        _deleteDialog = new ConfirmationDialog
        {
            Title = "Eliminar carta",
            OkButtonText = "Eliminar",
            CancelButtonText = "Cancelar",
        };
        AddChild(_deleteDialog);
        _deleteDialog.Confirmed += DeleteSelectedChart;

        GetNode<Button>("%NewChart").Pressed += () => _chartDialog.Open(null);
        _editChart.Pressed += () =>
        {
            if (_chart.Id != 0) _chartDialog.Open(_chart);
        };
        _deleteChart.Pressed += () =>
        {
            if (_chart.Id == 0) return;
            _deleteDialog.DialogText = "¿Eliminar la carta «" + _chart.Name + "» de " +
                                       (_store?.DatabasePath ?? UserDataPaths.ChartDatabaseFileName) +
                                       "? No se puede deshacer.";
            _deleteDialog.PopupCentered();
        };
        _chartSelect.ItemSelected += index => SelectChart(_chartSelect.GetItemId((int)index));

        try
        {
            _store = new NatalChartStore(UserDataPaths.ChartDatabasePath);
            _storeError = null;
        }
        catch (Exception ex) when (ex is ChartStoreException or InvalidOperationException)
        {
            _storeError = ex.Message;
            GD.PushError("Cartas natales: " + ex.Message);
        }

        ReloadCharts(_settings.ChartId);
    }

    private async Task LoadCatalogAsync()
    {
        try
        {
            PlaceCatalog catalog = await PlaceCatalogLoader.LoadAsync();
            // La continuación vuelve al hilo principal (contexto de sincronización de Godot).
            OnCatalogLoaded(catalog);
            // Segunda fase: catálogo completo con las localidades sin población registrada. Mismos índices para las
            // filas del principal, así que se sustituye sin perder la selección ni los resultados abiertos.
            if (!IsInsideTree()) return;
            PlaceCatalog? full = await PlaceCatalogLoader.LoadFullAsync();
            if (full is null) return;
            OnCatalogLoaded(full);
            GD.Print("Catálogo de lugares completo: ", full.Count, " localidades.");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            ShowError("Catálogo de lugares no disponible: " + ex.Message);
            GD.PushError(ex.Message);
        }
    }

    private void OnCatalogLoaded(PlaceCatalog catalog)
    {
        if (!IsInsideTree()) return;
        _catalog = catalog;
        _countryPicker.SetCatalog(catalog);
        _cityPicker.SetCatalog(catalog);
        _chartDialog.SetCatalog(catalog);

        bool changed = false;
        int country = catalog.IndexOfCountry(_settings.CountryCode);
        if (country >= 0) changed |= ApplyCountry(country);
        int city = catalog.IndexOfGeonameId(_settings.CityGeonameId);
        if (city >= 0) changed |= ApplyCity(city);
        if (changed && (_module is AppModule.Country or AppModule.City || ReturnInCity)) SetModule(_module);
        else UpdateContextBar();
    }

    private void OnCountryChosen(int index)
    {
        if (_catalog is null) return;
        ApplyCountry(index);
        _settings.CountryCode = _catalog.Countries[index].Code;
        _settings.Save();
        if (_module == AppModule.Country) SetModule(_module);
    }

    private void OnCityChosen(int index)
    {
        if (_catalog is null) return;
        ApplyCity(index);
        _settings.CityGeonameId = _catalog[index].GeonameId;
        _settings.Save();
        if (_module == AppModule.City || ReturnInCity) SetModule(_module);
    }

    /// <returns><c>true</c> si cambió el lugar.</returns>
    private bool ApplyCountry(int index)
    {
        CountryEntry country = _catalog!.Countries[index];
        PlaceEntry capital = _catalog[country.CapitalIndex];
        bool changed = capital.GeonameId != _countryCapital.GeonameId;
        _countryName = country.Name;
        _countryCapital = capital;
        _countryPicker.ShowValue(country.Name);
        FoundationChart? before = _foundation;
        RefreshFoundations(country.Code);
        return changed || before != _foundation;
    }

    private bool ApplyCity(int index)
    {
        PlaceEntry city = _catalog![index];
        bool changed = city.GeonameId != _city.GeonameId;
        _city = city;
        _cityPicker.ShowValue(_catalog.Describe(index));
        return changed;
    }

    /// <summary>Biblioteca de cartas fundacionales (<c>data/mundane/foundations.tsv</c>), una vez al arrancar.</summary>
    private void LoadFoundations()
    {
        try
        {
            using var reader = new StreamReader(new MemoryStream(GeoData.ReadDataBytes("mundane/foundations.tsv"), false));
            _foundations = FoundationLibrary.Load(reader);
        }
        catch (Exception ex) when (ex is IOException or FormatException)
        {
            _foundationsError = ex.Message;
            GD.PushError("Cartas fundacionales: " + ex.Message);
        }

        RefreshFoundations(_settings.CountryCode);
    }

    /// <summary>Rellena el selector con las cartas del país y elige la guardada en ajustes si es de ese país.</summary>
    private void RefreshFoundations(string countryCode)
    {
        _countryFoundations = _foundations?.ForCountry(countryCode) ?? [];
        _foundation = null;
        _foundationSelect.Clear();
        _foundationSelect.AddItem(_countryFoundations.Length == 0
            ? (_foundationsError is null ? "Sin cartas en la biblioteca" : "Biblioteca no disponible")
            : "— cielo actual en la capital", 0);
        if (_foundationsError is not null) _foundationSelect.SetItemTooltip(0, _foundationsError);
        for (int i = 0; i < _countryFoundations.Length; i++)
        {
            FoundationChart c = _countryFoundations[i];
            _foundationSelect.AddItem(FoundationDate(c) + "  ·  " + c.EventName, i + 1);
            _foundationSelect.SetItemTooltip(i + 1, c.Document + "\n" + c.PlaceName + "  " +
                                                    AstroText.Coordinates(c.Latitude, c.Longitude) +
                                                    "\nHora no documentada: mediodía de hora local media.");
            if (c.Key == _settings.FoundationKey)
            {
                _foundation = c;
                _foundationSelect.Select(i + 1);
            }
        }

        if (_foundation is null) _foundationSelect.Select(0);
        _foundationSelect.Disabled = _countryFoundations.Length == 0;
    }

    /// <param name="id">0 = cielo actual; i + 1 = carta i del país.</param>
    private void SelectFoundation(int id)
    {
        _foundation = id > 0 && id <= _countryFoundations.Length ? _countryFoundations[id - 1] : null;
        _settings.FoundationKey = _foundation?.Key ?? string.Empty;
        _settings.Save();
        if (_module == AppModule.Country) SetModule(_module);
    }

    /// <summary>Fecha gregoriana y, si el documento usa el calendario juliano, también la suya.</summary>
    private static string FoundationDate(FoundationChart c) =>
        c.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + (c.JulianCalendar
            ? " (" + c.DocumentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " jul.)"
            : string.Empty);

    /// <summary>Carta interior: la fundacional en País (si hay una elegida) o la natal elegida.</summary>
    private SavedChart NatalChart => _module == AppModule.Country && _foundation is not null
        ? _foundation.ToSavedChart()
        : _chart;

    /// <summary>Bi-rueda (carta fija + cielo en movimiento): Tránsitos, y País con carta fundacional.</summary>
    private bool IsBiWheel(AppModule module) =>
        module is AppModule.Transits or AppModule.Progressions || (module == AppModule.Country && _foundation is not null);

    /// <summary>Relee las cartas guardadas y selecciona <paramref name="preferredId"/> si existe.</summary>
    private void ReloadCharts(long preferredId)
    {
        _charts.Clear();
        if (_store is not null)
        {
            try
            {
                _charts.AddRange(_store.LoadAll());
            }
            catch (ChartStoreException ex)
            {
                _storeError = ex.Message;
            }
        }

        _chartSelect.Clear();
        if (_charts.Count == 0)
        {
            _chartSelect.AddItem(SampleChart.Name, 0);
            _chart = SampleChart;
        }
        else
        {
            _chart = _charts[0];
            for (int i = 0; i < _charts.Count; i++)
            {
                SavedChart c = _charts[i];
                _chartSelect.AddItem(c.Name + "  ·  " + c.BirthLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    (int)c.Id);
                _chartSelect.SetItemTooltip(i, c.PlaceName + "  " + AstroText.Coordinates(c.Latitude, c.Longitude) + "  " +
                                               c.TimeZoneId);
                if (c.Id == preferredId) _chart = c;
            }
        }

        _chartSelect.Select(Math.Max(0, _chartSelect.GetItemIndex((int)_chart.Id)));
        _editChart.Disabled = _chart.Id == 0;
        _deleteChart.Disabled = _chart.Id == 0;
        GetNode<Button>("%NewChart").Disabled = _store is null;
    }

    private void SelectChart(long id)
    {
        foreach (SavedChart c in _charts)
        {
            if (c.Id != id) continue;
            _chart = c;
            break;
        }

        _editChart.Disabled = _chart.Id == 0;
        _deleteChart.Disabled = _chart.Id == 0;
        _settings.ChartId = _chart.Id;
        _settings.Save();
        if (IsPersonal(_module)) SetModule(_module);
    }

    private void OnChartSubmitted(SavedChart chart)
    {
        if (_store is null)
        {
            _chartDialog.ShowError("No hay base de datos de cartas: " + _storeError);
            return;
        }

        SavedChart saved;
        try
        {
            saved = _store.Save(chart);
        }
        catch (Exception ex) when (ex is ChartStoreException or ArgumentException or KeyNotFoundException)
        {
            _chartDialog.ShowError(ex.Message);
            return;
        }

        _chartDialog.Close();
        ReloadCharts(saved.Id);
        SelectChart(saved.Id);
        if (!IsPersonal(_module))
        {
            SetModule(AppModule.Natal);
            GetNode<Button>(ModuleNode(AppModule.Natal)).ButtonPressed = true;
        }
    }

    private void DeleteSelectedChart()
    {
        if (_store is null || _chart.Id == 0) return;
        try
        {
            _store.Delete(_chart.Id);
        }
        catch (ChartStoreException ex)
        {
            ShowError(ex.Message);
            return;
        }

        ReloadCharts(0);
        _settings.ChartId = _chart.Id;
        _settings.Save();
        if (IsPersonal(_module)) SetModule(_module);
    }

    /// <summary>Muestra en la barra de contexto los controles del módulo activo.</summary>
    private void UpdateContextBar()
    {
        foreach (Control c in _countryControls) c.Visible = _module == AppModule.Country;
        // La revolución solar relocalizada usa la ciudad de Ciudad: se elige aquí mismo.
        foreach (Control c in _cityControls) c.Visible = _module == AppModule.City || ReturnInCity;
        foreach (Control c in _chartControls) c.Visible = IsPersonal(_module);
        // En Revolución solar la barra lleva además año, relocalización y bi-rueda: las cartas se gestionan desde Natal.
        bool manage = _module is AppModule.Natal or AppModule.Transits or AppModule.Progressions;
        GetNode<Control>("%NewChart").Visible = manage;
        _editChart.Visible = manage;
        _deleteChart.Visible = manage;
        _cityPicker.CustomMinimumSize = new Vector2(ReturnInCity ? 300 : 420, 0);
        foreach (Control c in _returnControls) c.Visible = _module == AppModule.SolarReturn;
        // «Carta» y «Estrellas» en todos los módulos; Ciclos, Eclipses y Mapa donde aplican.
        foreach (Control c in _viewControls) c.Visible = true;
        _viewCycles.Visible = _module is AppModule.World || (IsBiWheel(_module) && _module != AppModule.Progressions);
        _viewEclipses.Visible = _module == AppModule.World;
        _viewMap.Visible = _module == AppModule.City;
        _placeInfo.Text = _module switch
        {
            AppModule.Country when _foundation is not null => _foundation.PlaceName + "  ·  " +
                                                              AstroText.Coordinates(_foundation.Latitude, _foundation.Longitude) +
                                                              "  ·  hora no documentada (mediodía LMT)",
            AppModule.Country => AstroText.Coordinates(_countryCapital.Latitude, _countryCapital.Longitude) + "  ·  " +
                                 _countryCapital.TimeZoneId,
            AppModule.City => AstroText.Coordinates(_city.Latitude, _city.Longitude) + "  ·  " + _city.TimeZoneId,
            AppModule.SolarReturn when _returnRelocated => AstroText.Coordinates(_city.Latitude, _city.Longitude) + "  ·  " +
                                                           _city.TimeZoneId,
            AppModule.Natal or AppModule.Transits or AppModule.SolarReturn or AppModule.Progressions => _chart.PlaceName + "  ·  " +
                                                     AstroText.Coordinates(_chart.Latitude, _chart.Longitude) + "  ·  " +
                                                     _chart.TimeZoneId,
            _ => "Geocéntrico · hora UTC",
        };
    }

    // ───────────────────────── Configuración por módulo ─────────────────────────

    private SkyTimelineOptions OptionsFor(AppModule module) => module switch
    {
        // Con carta fundacional, País es una bi-rueda como Tránsitos: casas de la carta fija.
        AppModule.Country when _foundation is not null => new SkyTimelineOptions { Ayanamsa = _ayanamsa, HalfSpanDays = 60 },
        AppModule.Country => new SkyTimelineOptions
        {
            Ayanamsa = _ayanamsa,
            HouseLocation = _countryCapital.Location,
            HouseSystem = _houseSystem,
            HalfSpanDays = 10,
        },
        AppModule.City => new SkyTimelineOptions
        {
            Ayanamsa = _ayanamsa,
            HouseLocation = _city.Location,
            HouseSystem = _houseSystem,
            Topocentric = _city.Location,
            HalfSpanDays = 7,
        },
        _ => new SkyTimelineOptions { Ayanamsa = _ayanamsa, HalfSpanDays = 60 },
    };

    private string TitleFor(AppModule module) => module switch
    {
        AppModule.World => "MUNDANA · MUNDIAL   geocéntrico, sin casas",
        AppModule.Country when _foundation is not null => "MUNDANA · PAÍS   tránsitos sobre " + _foundation.EventName + " · " +
                                                          _foundation.PlaceName + "  " + FoundationDate(_foundation) +
                                                          " (hora no documentada)",
        AppModule.Country => "MUNDANA · PAÍS   " + _countryName + " (capital " + _countryCapital.Name + ")  " +
                             AstroText.Coordinates(_countryCapital.Latitude, _countryCapital.Longitude),
        AppModule.City => "MUNDANA · CIUDAD   " + _city.Name + "  " + AstroText.Coordinates(_city.Latitude, _city.Longitude) +
                          "  topocéntrico",
        AppModule.Natal => "PERSONAL · NATAL   " + _chart.Name + " · " + _chart.PlaceName + "  " + BirthLocalText(),
        AppModule.SolarReturn => SolarReturnTitle(),
        AppModule.Progressions => "PERSONAL · PROGRESIONES   " + _chart.Name + "  " + BirthLocalText(),
        _ => "PERSONAL · TRÁNSITOS   sobre natal de " + _chart.Name + "  " + BirthLocalText(),
    };

    private string StatusFor(AppModule module)
    {
        string[] unavailable = _streaming?.Active.Unavailable ?? _natal?.Unavailable ?? [];
        if (module == AppModule.Natal && _natal is not null) unavailable = _natal.Unavailable;
        if (module == AppModule.SolarReturn && (_returnLunar ? _lunarReturn?.Chart : _solarReturn?.Chart) is Chart shown) unavailable = shown.Unavailable;
        string text = module switch
        {
            AppModule.Natal => "Carta natal fija. Hora civil " + _chart.TimeZoneId + " → UTC con DST histórico." +
                               SampleHint(),
            AppModule.SolarReturn => SolarReturnStatus(),
            AppModule.Progressions => "Bi-rueda: natal (interior) y progresiones secundarias (exterior), un día de efemérides por " +
                                      "año de vida. AC y MC progresados por arco solar; casas natales." + SampleHint(),
            AppModule.Transits => "Bi-rueda: natal (interior) y tránsitos geocéntricos (exterior), casas natales." +
                                  SampleHint(),
            AppModule.City => "Posiciones topocéntricas y casas en la ciudad; precálculo de ±7 días.",
            AppModule.Country when _foundation is not null =>
                "Bi-rueda: carta fundacional (interior; fecha oficial, hora no documentada: mediodía de hora local " +
                "media, así que casas, ángulos y Luna son orientativos) y tránsitos geocéntricos (exterior).",
            AppModule.Country => "Posiciones geocéntricas y casas en las coordenadas nacionales.",
            _ => "Posiciones geocéntricas; ejes equinoccial y solsticial verdaderos como referencia.",
        };
        return unavailable.Length == 0 ? text : text + "   No calculado: " + string.Join("; ", unavailable);
    }

    private string ZoneFor(AppModule module) => module switch
    {
        AppModule.Country => _countryCapital.TimeZoneId,
        AppModule.City => _city.TimeZoneId,
        AppModule.SolarReturn when _returnRelocated => _city.TimeZoneId,
        AppModule.Natal or AppModule.Transits or AppModule.SolarReturn or AppModule.Progressions => _chart.TimeZoneId,
        _ => "Etc/UTC",
    };

    private string BirthLocalText() =>
        _chart.BirthLocal.ToString(_chart.BirthLocal.Second == 0 ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture) + " " + _chart.TimeZoneId;

    private string SampleHint()
    {
        if (_storeError is not null) return "   Cartas guardadas no disponibles: " + _storeError;
        return _chart.Id == 0 ? "   Carta de ejemplo: crea la tuya con «Nueva»." : string.Empty;
    }

    private ZodiacSettings CurrentZodiac() =>
        _mode == ZodiacMode.Sidereal ? ZodiacSettings.Sidereal(_ayanamsa) : ZodiacSettings.Tropical;

    private static string ModuleNode(AppModule module) => module switch
    {
        AppModule.Country => "%Country",
        AppModule.City => "%City",
        AppModule.Natal => "%Natal",
        AppModule.Transits => "%Transits",
        AppModule.SolarReturn => "%SolarReturn",
        AppModule.Progressions => "%Progressions",
        _ => "%World",
    };

    private void BindModule(string path, AppModule module, ButtonGroup group)
    {
        var button = GetNode<Button>(path);
        button.ToggleMode = true;
        button.ButtonGroup = group;
        button.Pressed += () => SetModule(module);
    }

    private static void SetEnabled(Control control, bool enabled)
    {
        switch (control)
        {
            case BaseButton b:
                b.Disabled = !enabled;
                break;
            case LineEdit e:
                e.Editable = enabled;
                break;
            case Slider slider:
                slider.Editable = enabled;
                break;
        }
    }

    private void ShowError(string message)
    {
        _status.Text = message;
        SetStatusColor(true);
    }

    private void SetStatusColor(bool error)
    {
        _statusIsError = error;
        _status.AddThemeColorOverride("font_color", error ? InstrumentTheme.Error : InstrumentTheme.TextDim);
    }

    private void Redraw()
    {
        _wheel.Refresh();
        _table.QueueRedraw();
    }

    // ───────────────────────── Ciclos (vistas de Tránsitos y Mundial) ─────────────────────────

    private void SetupCyclesView()
    {
        _cycles = GetNode<CyclesPanel>("%Cycles");
        _worldCycles = GetNode<CyclesPanel>("%WorldCycles");
        _countryCycles = GetNode<CyclesPanel>("%CountryCycles");
        _eclipses = GetNode<EclipsesPanel>("%Eclipses");
        _viewEclipses = GetNode<Button>("%ViewEclipses");
        _map = GetNode<WorldMap2D>("%Map");
        _viewMap = GetNode<Button>("%ViewMap");
        _viewMap.ToggleMode = true;
        _map.PlaceClicked += OnMapClicked;
        _viewChart = GetNode<Button>("%ViewChart");
        _viewCycles = GetNode<Button>("%ViewCycles");
        _viewControls = [GetNode<Control>("%ViewSep"), GetNode<Control>("%ViewLabel"), _viewChart, _viewCycles];
        var group = new ButtonGroup();
        _viewChart.ToggleMode = true;
        _viewCycles.ToggleMode = true;
        _viewChart.ButtonGroup = group;
        _viewCycles.ButtonGroup = group;
        _viewEclipses.ToggleMode = true;
        _viewEclipses.ButtonGroup = group;
        _viewChart.ButtonPressed = true;
        _viewChart.Pressed += () => SetCyclesView(false);
        _viewCycles.Pressed += () => SetCyclesView(true);
        _viewEclipses.Pressed += ShowEclipsesView;
        _viewMap.ButtonGroup = group;
        _viewMap.Pressed += ShowMapView;
        _stars = GetNode<StarsPanel>("%Stars");
        _viewStars = GetNode<Button>("%ViewStars");
        _viewStars.ToggleMode = true;
        _viewStars.ButtonGroup = group;
        _viewStars.Pressed += ShowStarsView;
        _eclipses.EclipseChosen += OnCycleEventChosen;
        _cycles.EventChosen += OnCycleEventChosen;
        _worldCycles.EventChosen += OnCycleEventChosen;
        _countryCycles.EventChosen += OnCycleEventChosen;
    }

    /// <summary>Elige «Carta» o «Ciclos» en el módulo activo (cada módulo recuerda su vista).</summary>
    private void SetCyclesView(bool show)
    {
        _showStars = false;
        if (_module == AppModule.World)
        {
            _showWorldCycles = show;
            _showEclipses = false;
        }
        else if (_module == AppModule.City)
        {
            _showMap = false;
        }
        else if (_module == AppModule.Country)
        {
            _showCountryCycles = show;
        }
        else
        {
            _showCycles = show;
        }

        UpdateCyclesView();
        _dirty = true;
    }

    /// <summary>Vista «Eclipses» de Mundial.</summary>
    private void ShowEclipsesView()
    {
        _showStars = false;
        _showWorldCycles = false;
        _showEclipses = true;
        UpdateCyclesView();
        _dirty = true;
    }

    private bool EclipsesShown => !_showStars && _module == AppModule.World && _showEclipses;

    private bool MapShown => !_showStars && _module == AppModule.City && _showMap;

    /// <summary>Vista «Estrellas»: todas las estrellas fijas del catálogo en el instante de la carta.</summary>
    private void ShowStarsView()
    {
        _showStars = true;
        UpdateCyclesView();
        _dirty = true;
    }

    /// <summary>Instante que representa la carta mostrada: el de la natal en Natal y el del retorno en Revolución solar
    /// (el tiempo no se mueve), y el mostrado en el resto.</summary>
    private double ChartJd() => _module switch
    {
        AppModule.Natal => _natalFrame.JulianDayUt,
        AppModule.SolarReturn => _returnFrame.JulianDayUt,
        _ => _jd,
    };

    /// <summary>Instante del cielo que se lista (y de la lista de estrellas): el de la carta, salvo en Progresiones, donde
    /// es el día progresado.</summary>
    private double StarsJd() => ProgressionsShown ? SkyJd() : ChartJd();

    /// <summary>Vista «Mapa» de Ciudad: carga el contorno del mundo la primera vez (acción del usuario).</summary>
    private void ShowMapView()
    {
        _showStars = false;
        _showMap = true;
        if (!_mapLoaded)
        {
            _mapLoaded = true;
            try
            {
                using var stream = new System.IO.MemoryStream(GeoData.ReadBytes("world.tsv.gz"), false);
                _map.SetOutline(Core.Geo.WorldOutline.Load(stream));
            }
            catch (Exception ex) when (ex is System.IO.IOException or FormatException)
            {
                ShowError("Mapa no disponible: " + ex.Message);
            }
        }

        UpdateCyclesView();
        _dirty = true;
    }

    /// <summary>
    /// Precálculo geocéntrico (Sol a Plutón, ±60 días) para las líneas de astrocartografía del instante; la carta de
    /// Ciudad es topocéntrica y no sirve (paralaje de la Luna ~1°). Acción puntual al mostrar el mapa.
    /// </summary>
    private void StartAstroMap()
    {
        if (_mapStreaming is not null) return;
        EphemerisService? service = EphemerisHost.Service;
        if (service is null) return;
        _mapStreaming = new StreamingSkyTimeline(service, new SkyTimelineOptions
        {
            Bodies = CelestialBodies.Planets,
            AspectBodies = [],
            Aspects = [],
            Ayanamsa = _ayanamsa,
            HalfSpanDays = 60,
        });
        _mapStreaming.BuildNow(_jd, QuickHalfSpan);
        _mapShownJd = double.NaN;
        RefreshEclipsePath();
    }

    /// <summary>
    /// Eclipse solar con máximo a ±15 días del instante (el más cercano) y su línea central para el mapa. Acción
    /// puntual (salto, paso, pausa o mostrar el mapa): durante la reproducción se conserva el eclipse elegido y solo
    /// se mueve el punto de la sombra.
    /// </summary>
    private void RefreshEclipsePath()
    {
        EphemerisService? service = EphemerisHost.Service;
        if (_mapStreaming is null || service is null) return;
        try
        {
            // La búsqueda cubre ±45 días y vale mientras el instante siga a menos de 30 del centro: los pasos de
            // ±1 h / ±1 día y los saltos cercanos no vuelven a buscar (cada búsqueda ocupa el hilo principal ~65 ms).
            if (double.IsNaN(_eclipseSearchJd) ||
                Math.Abs(_jd - _eclipseSearchJd) > EclipseSearchHalfSpan - EclipseNearDays)
            {
                _nearEclipses = new EclipseSearch(service).Find(Math.Max(_jd - EclipseSearchHalfSpan, MinJd),
                    Math.Min(_jd + EclipseSearchHalfSpan, MaxJd), solar: true, lunar: false, ZodiacSettings.Tropical);
                _eclipseSearchJd = _jd;
            }

            Eclipse? nearest = null;
            foreach (Eclipse e in _nearEclipses)
            {
                if (Math.Abs(e.MaximumJd - _jd) > EclipseNearDays) continue;
                if (nearest is null || Math.Abs(e.MaximumJd - _jd) < Math.Abs(nearest.Value.MaximumJd - _jd))
                    nearest = e;
            }

            if (nearest is null)
            {
                _eclipsePath = null;
                _map.SetEclipsePath(null, string.Empty);
                return;
            }

            if (_eclipsePath is not null && _eclipsePath.Eclipse.MaximumJd == nearest.Value.MaximumJd) return;
            _eclipsePath = EclipsePath.Compute(service, nearest.Value);
            JulianDate.FromJulianDay(nearest.Value.MaximumJd, out int y, out int m, out int d, out int h, out int min,
                out _);
            string label = string.Create(CultureInfo.InvariantCulture,
                $"{EclipseText.Type(nearest.Value.Type)} {d:00}-{m:00}-{y} {h:00}:{min:00} UT");
            _map.SetEclipsePath(_eclipsePath, label);
        }
        catch (EphemerisException ex)
        {
            _eclipsePath = null;
            _map.SetEclipsePath(null, string.Empty);
            ShowError("Eclipse no disponible: " + ex.Message);
        }
    }

    private void StopAstroMap()
    {
        _mapStreaming?.Dispose();
        _mapStreaming = null;
        _mapShownJd = double.NaN;
        _eclipsePath = null;
        _eclipseSearchJd = double.NaN;
        _map?.SetLines(null);
        _map?.SetEclipsePath(null, string.Empty);
    }

    /// <summary>Clic en el mapa: la ciudad pasa a ser el núcleo más poblado a menos de ~12 px (o el más cercano).</summary>
    private void OnMapClicked(double latitude, double longitude, double degreesPerPixel)
    {
        if (_catalog is null)
        {
            ShowError("El catálogo de lugares aún se está cargando.");
            return;
        }

        double radiusKm = Math.Max(5, 12 * degreesPerPixel * 111.19 * Math.Cos(latitude * Math.PI / 180));
        int index = _catalog.PickNear(latitude, longitude, radiusKm);
        if (index >= 0) OnCityChosen(index);
    }

    /// <summary>Panel de ciclos visible en el módulo activo; null si se muestra la carta.</summary>
    private CyclesPanel? ActiveCycles() => _showStars ? null : _module switch
    {
        AppModule.Transits when _showCycles => _cycles,
        AppModule.World when _showWorldCycles => _worldCycles,
        AppModule.Country when _showCountryCycles && _foundation is not null => _countryCycles,
        _ => null,
    };

    /// <summary>
    /// Muestra la tabla de la carta o la vista Ciclos del módulo y le pasa la natal (Tránsitos) y el zodiaco
    /// vigentes.
    /// </summary>
    private void UpdateCyclesView()
    {
        CyclesPanel? active = ActiveCycles();
        bool eclipses = EclipsesShown;
        bool map = MapShown;
        bool stars = _showStars;
        _table.Visible = active is null && !eclipses && !map && !stars;
        _map.Visible = map;
        _viewMap.SetPressedNoSignal(map);
        if (map) _map.SetPlace(_city.Latitude, _city.Longitude, _city.Name);
        if (map) StartAstroMap();
        else StopAstroMap();
        _mapShownJd = double.NaN; // la ciudad (origen del Espacio Local) puede haber cambiado
        _cycles.Visible = active == _cycles;
        _worldCycles.Visible = active == _worldCycles;
        _countryCycles.Visible = active == _countryCycles;
        _eclipses.Visible = eclipses;
        _stars.Visible = stars;
        _viewStars.SetPressedNoSignal(stars);
        _viewChart.SetPressedNoSignal(active is null && !eclipses && !map && !stars);
        if (stars) _stars.Configure(EphemerisHost.Service, CurrentZodiac(), _table.Frame, _table.Natal);
        _viewCycles.SetPressedNoSignal(active is not null);
        _viewEclipses.SetPressedNoSignal(eclipses);
        if (eclipses) _eclipses.Configure(EphemerisHost.Service, CurrentZodiac(), _jd);
        if (active == _cycles)
            _cycles.Configure(EphemerisHost.Service, _natal?.JulianDayUt,
                new GeoLocation(_chart.Latitude, _chart.Longitude, _chart.AltitudeMeters), CurrentZodiac(),
                "la natal de " + _chart.Name, _jd);
        else if (active == _countryCycles && _foundation is not null)
            // Hora no documentada: sin ASC/MC natales (lugar nulo).
            _countryCycles.Configure(EphemerisHost.Service, _natal?.JulianDayUt, null, CurrentZodiac(),
                _foundation.EventName + " (" + FoundationDate(_foundation) + ")", _jd);
        else if (active == _worldCycles)
            _worldCycles.Configure(EphemerisHost.Service, null, null, CurrentZodiac(), string.Empty, _jd);
    }

    /// <summary>Evento elegido en la tabla o el mapa de ciclos: la bi-rueda salta a ese instante.</summary>
    private void OnCycleEventChosen(double jd)
    {
        if (_playing) TogglePlay(_direction);
        JumpTo(jd);
    }

    // ───────────────────────── Verificación (línea de comandos) ─────────────────────────

    private void ParseCommandLine()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg == "--verify-gc") _verifier = new GcVerifier();
            else if (arg.StartsWith("--screenshot=", StringComparison.Ordinal)) _screenshotPath = arg["--screenshot=".Length..];
            else if (arg.StartsWith("--theme=", StringComparison.Ordinal) &&
                     Enum.TryParse(arg["--theme=".Length..], true, out ThemeKind theme))
            {
                SetTheme(theme, persist: false);
            }
            else if (arg.StartsWith("--export-csv=", StringComparison.Ordinal))
            {
                // Guarda la tabla CSV de la vista en el frame 45 y sale (como --screenshot).
                _exportCsvPath = arg["--export-csv=".Length..];
            }
            else if (arg == "--about")
            {
                // Ventana «Acerca de» abierta (para capturas).
                _aboutDialog.CallDeferred(AboutDialog.MethodName.Open);
            }
            else if (arg == "--map")
            {
                // Vista Mapa de Ciudad (con --module=city).
                _showMap = true;
            }
            else if (arg.StartsWith("--map-zoom=", StringComparison.Ordinal) &&
                     double.TryParse(arg["--map-zoom=".Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out double mapZoom))
            {
                // Mapa ampliado y centrado en la ciudad (con --map), p. ej. --map-zoom=6.
                _verifyMapZoom = mapZoom;
            }
            else if (arg == "--local-space")
            {
                _map.ShowLocalSpace(true);
            }
            else if (arg == "--stars")
            {
                // Vista Estrellas (lista completa de estrellas fijas) en el módulo elegido.
                _showStars = true;
            }
            else if (arg == "--stars-conjunctions")
            {
                // Vista Estrellas con «Solo conjunciones».
                _showStars = true;
                _stars.ShowConjunctionsOnlyForVerification();
            }
            else if (arg == "--eclipses")
            {
                // Vista Eclipses de Mundial (con --module=world).
                _showEclipses = true;
            }
            else if (arg == "--cycles")
            {
                // Vista Ciclos del módulo elegido con --module (Tránsitos o Mundial).
                _showCycles = true;
                _showWorldCycles = true;
                _showCountryCycles = true;
            }
            else if (arg.StartsWith("--foundation=", StringComparison.Ordinal))
            {
                // Carta fundacional en País (con --module=country), p. ej. --foundation=us-1776.
                VerifyFoundation(arg["--foundation=".Length..]);
            }
            else if (arg.StartsWith("--select=", StringComparison.Ordinal) &&
                     Enum.TryParse(arg["--select=".Length..], true, out CelestialBody selected))
            {
                // Fija un cuerpo como con un clic (resaltado en rueda y tabla, aspectos filtrados), p. ej. --select=Mars.
                _selection.TogglePinned(new BodyRef(selected, false));
            }
            else if (arg.StartsWith("--select-natal=", StringComparison.Ordinal) &&
                     Enum.TryParse(arg["--select-natal=".Length..], true, out CelestialBody selectedNatal))
            {
                // Igual, pero el cuerpo de la carta fija de una bi-rueda.
                _selection.TogglePinned(new BodyRef(selectedNatal, true));
            }
            else if (arg.StartsWith("--return-year=", StringComparison.Ordinal) &&
                     int.TryParse(arg["--return-year=".Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int returnYear))
            {
                // Año de la revolución solar (con --module=solarreturn).
                _returnYear = returnYear;
            }
            else if (arg == "--return-lunar")
            {
                // Revolución lunar en curso en el instante de --jd (con --module=solarreturn).
                _returnLunar = true;
                _returnMoonButton.ButtonPressed = true;
                UpdateReturnKind();
            }
            else if (arg == "--return-over-natal")
            {
                _returnOverNatal = true;
                _returnOverNatalButton.SetPressedNoSignal(true);
            }
            else if (arg == "--return-relocated")
            {
                // Revolución solar levantada en la ciudad de Ciudad.
                _returnRelocated = true;
                _returnRelocatedButton.SetPressedNoSignal(true);
            }
            else if (arg == "--sidereal")
            {
                _mode = ZodiacMode.Sidereal;
                _siderealButton.ButtonPressed = true;
            }
            else if (arg.StartsWith("--module=", StringComparison.Ordinal) &&
                     Enum.TryParse(arg["--module=".Length..], true, out AppModule module))
            {
                _module = module;
            }
            else if (arg.StartsWith("--jd=", StringComparison.Ordinal) &&
                     double.TryParse(arg["--jd=".Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out double jd))
            {
                _jd = Math.Clamp(jd, MinJd, MaxJd);
                _anchorJd = _jd;
            }
        }
    }

    private void SaveCsvForVerification()
    {
        try
        {
            CurrentCsv().Save(_exportCsvPath!);
            GD.Print("CSV guardado: " + _exportCsvPath);
            GetTree().Quit(0);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr("CSV fallido: " + ex.Message);
            GetTree().Quit(1);
        }
    }

    private void SaveScreenshot()
    {
        Image image = GetViewport().GetTexture().GetImage();
        Error result = image.SavePng(_screenshotPath!);
        GD.Print($"Captura {(result == Error.Ok ? "guardada" : "fallida: " + result)}: {_screenshotPath}");
        GetTree().Quit(result == Error.Ok ? 0 : 1);
    }

    // Puntos de control usados por GcVerifier (acciones del usuario simuladas entre tramos medidos).
    internal void VerifySetModule(AppModule module) => SetModule(module);

    internal void VerifySetZodiac(ZodiacMode mode) => SetZodiacMode(mode);

    internal void VerifyPlay(int speedIndex)
    {
        _speedIndex = speedIndex;
        _direction = 1;
        _playing = true;
    }

    internal void VerifyPause() => _playing = false;

    /// <summary>Tiempo de dibujo acumulado (µs) de la rueda y de la tabla, para <see cref="GcVerifier"/>.</summary>
    internal double VerifyWheelMicroseconds => _wheel.DrawMicroseconds;

    internal double VerifyTableMicroseconds => _table.DrawMicroseconds;

    internal int VerifyBackdropDraws => _wheel.BackdropDrawCount;

    internal void VerifyScrub(double offsetDays) => _scrub.Value = offsetDays;

    /// <summary>Vista Ciclos del módulo activo (Tránsitos o Mundial) con una búsqueda síncrona.</summary>
    internal void VerifyCycles(bool transitPairs)
    {
        SetCyclesView(true);
        ActiveCycles()?.SearchNowForVerification(transitPairs);
    }

    /// <summary>Elige una carta fundacional por clave (cambia el país de la lista; no se guarda en ajustes).</summary>
    internal void VerifyFoundation(string key)
    {
        if (_foundations?.Find(key) is not FoundationChart chart) return;
        _settings.FoundationKey = key;
        _settings.CountryCode = chart.CountryCode;
        RefreshFoundations(chart.CountryCode);
    }

    /// <summary>Vista Eclipses de Mundial con una búsqueda síncrona.</summary>
    internal void VerifyEclipses()
    {
        SetModule(AppModule.World);
        ShowEclipsesView();
        _eclipses.SearchNowForVerification();
    }

    /// <summary>Vista Mapa de Ciudad.</summary>
    /// <summary>Mapa de Ciudad con Espacio Local y el eclipse total del 12-08-2026 (la sombra cruza España).</summary>
    internal void VerifyMap()
    {
        SetModule(AppModule.City);
        _map.ShowLocalSpace(true);
        JumpTo(2461265.19);
        ShowMapView();
        // Ampliado sobre la península: costas, líneas y sombra desbordan el marco y se tapan.
        _map.SetView(3, _city.Latitude, _city.Longitude);
    }

    /// <summary>Vista Estrellas del módulo activo con las posiciones calculadas de forma síncrona.</summary>
    internal void VerifyStars()
    {
        ShowStarsView();
        _stars.ComputeNowForVerification(StarsJd());
    }

    /// <summary>True si la vista Estrellas muestra las posiciones del instante actual (verificación).</summary>
    internal bool VerifyStarsAtShownInstant() =>
        _stars.Visible && _stars.Sky is { } sky && sky.JulianDayUt.Equals(StarsJd());

    internal int DrawCount => _wheel.DrawCount + _table.DrawCount + _cycles.DrawCount + _worldCycles.DrawCount +
                              _countryCycles.DrawCount +
                              _eclipses.DrawCount + _map.DrawCount + _stars.DrawCount;
}
