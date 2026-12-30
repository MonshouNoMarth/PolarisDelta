using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Eclipses;

/// <summary>
/// Vista Eclipses de Mundial: eclipses solares y lunares de un rango de fechas (<see cref="EclipseSearch"/>) en una
/// tabla (<see cref="EclipseTable2D"/>) con el detalle de contactos del elegido. Elegir uno mueve la rueda a su
/// máximo.
/// </summary>
/// <remarks>
/// La búsqueda corre en un hilo de fondo (Task). <see cref="Poll"/> se llama por frame desde <see cref="MainView"/>:
/// comprueba si terminó y marca el eclipse siguiente al instante sin asignar; al terminar se prepara la tabla una vez.
/// </remarks>
public partial class EclipsesPanel : VBoxContainer
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "yyyy-MM", "yyyy", "dd/MM/yyyy"];
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    private Label _title = null!;
    private Button _solar = null!;
    private Button _lunar = null!;
    private LineEdit _from = null!;
    private LineEdit _to = null!;
    private Button _search = null!;
    private Label _summary = null!;
    private Label _detail = null!;
    private EclipseTable2D _table = null!;

    private EphemerisService? _ephemeris;
    private ZodiacSettings _zodiac = ZodiacSettings.Tropical;
    private Eclipse[] _eclipses = [];

    /// <summary>Eclipses del último resultado (para exportar).</summary>
    internal Eclipse[] Results => _eclipses;
    private Task<Eclipse[]>? _task;
    private CancellationTokenSource? _cancel;
    private bool _rangeSet;
    private ulong _startedMs;

    /// <summary>El usuario eligió un eclipse: instante del máximo (día juliano UT).</summary>
    public event Action<double>? EclipseChosen;

    public int DrawCount => _table.DrawCount;

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        _title = new Label { ThemeTypeVariation = "DimLabel", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        AddChild(_title);

        var row = new HBoxContainer();
        row.AddChild(new Label { Text = "Eclipses", ThemeTypeVariation = "DimLabel", CustomMinimumSize = new Vector2(78, 0) });
        _solar = Toggle("☉ Solares", "Eclipses de Sol (totales, anulares, híbridos y parciales).");
        _lunar = Toggle("☽ Lunares", "Eclipses de Luna (totales, parciales y penumbrales).");
        row.AddChild(_solar);
        row.AddChild(_lunar);
        row.AddChild(new Control { CustomMinimumSize = new Vector2(10, 0) });
        row.AddChild(new Label { Text = "Desde", ThemeTypeVariation = "DimLabel" });
        _from = DateField();
        row.AddChild(_from);
        row.AddChild(new Label { Text = "Hasta", ThemeTypeVariation = "DimLabel" });
        _to = DateField();
        row.AddChild(_to);
        row.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _search = new Button { Text = "Buscar", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(92, 0) };
        _search.Pressed += OnSearchPressed;
        row.AddChild(_search);
        AddChild(row);
        _from.TextSubmitted += _ => StartSearch();
        _to.TextSubmitted += _ => StartSearch();

        _summary = new Label
        {
            ThemeTypeVariation = "DimLabel", TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            Text = "Elige el rango (fechas UT) y pulsa Buscar.",
        };
        AddChild(_summary);
        _table = new EclipseTable2D { SizeFlagsVertical = SizeFlags.ExpandFill };
        AddChild(_table);
        _table.RowChosen += OnRowChosen;
        _detail = new Label
        {
            ThemeTypeVariation = "DimLabel", AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(0, 40),
            Text = "Elige un eclipse para ver sus contactos.",
        };
        AddChild(_detail);
    }

    public override void _ExitTree()
    {
        _cancel?.Cancel();
        _cancel?.Dispose();
        _cancel = null;
    }

    /// <summary>Contexto (acción del usuario). Si cambia el zodiaco y ya había resultados, se repite la búsqueda
    /// para expresar las longitudes en el zodiaco nuevo (los instantes no cambian).</summary>
    public void Configure(EphemerisService? ephemeris, ZodiacSettings zodiac, double currentJd)
    {
        bool changed = zodiac != _zodiac;
        _ephemeris = ephemeris;
        _zodiac = zodiac;
        if (!_rangeSet)
        {
            JulianDate.FromJulianDay(currentJd, out int year, out _, out _, out _, out _, out _);
            _from.Text = Math.Max(year - 5, 1201).ToString("D4", CultureInfo.InvariantCulture) + "-01-01";
            _to.Text = Math.Min(year + 15, 2399).ToString("D4", CultureInfo.InvariantCulture) + "-01-01";
            _rangeSet = true;
        }

        _title.Text = "ECLIPSES · globales (máximo y contactos en la Tierra)   " + AstroText.Zodiac(zodiac) +
                      " · instantes en UT";
        if (changed && _eclipses.Length > 0) StartSearch();
    }

    /// <summary>Por frame: recoge el resultado de la búsqueda y marca el eclipse siguiente. Sin asignaciones salvo
    /// al recibir un resultado nuevo.</summary>
    public void Poll(double currentJd)
    {
        if (_task is { IsCompleted: true }) OnSearchFinished();
        _table.SetCurrent(FirstAfter(currentJd));
    }

    public void Redraw() => _table.QueueRedraw();

    /// <summary>Búsqueda síncrona para la verificación por línea de comandos y las capturas.</summary>
    internal void SearchNowForVerification()
    {
        if (_ephemeris is null)
        {
            GD.PushError("Eclipses: Swiss Ephemeris no está inicializado.");
            return;
        }

        if (!TryReadRange(out double start, out double end, out string? error))
        {
            GD.PushError("Eclipses: " + error);
            return;
        }

        var clock = System.Diagnostics.Stopwatch.StartNew();
        ShowResult(new EclipseSearch(_ephemeris).Find(start, end, _solar.ButtonPressed, _lunar.ButtonPressed, _zodiac),
            clock.Elapsed.TotalSeconds);
    }

    /// <summary>Elige el primer eclipse posterior a <paramref name="jd"/> (capturas por línea de comandos).</summary>
    internal void ChooseNextForVerification(double jd)
    {
        int index = FirstAfter(jd);
        if (index < 0) return;
        _table.Select(index);
        OnRowChosen(index);
    }

    private void OnSearchPressed()
    {
        if (_task is { IsCompleted: false })
        {
            _cancel?.Cancel();
            return;
        }

        StartSearch();
    }

    private void StartSearch()
    {
        if (_ephemeris is not EphemerisService ephemeris)
        {
            ShowError("Swiss Ephemeris no está inicializado.");
            return;
        }

        if (!TryReadRange(out double start, out double end, out string? error))
        {
            ShowError(error!);
            return;
        }

        if (!_solar.ButtonPressed && !_lunar.ButtonPressed)
        {
            ShowError("Elige eclipses solares, lunares o ambos.");
            return;
        }

        _cancel?.Cancel();
        _cancel?.Dispose();
        _cancel = new CancellationTokenSource();
        CancellationToken token = _cancel.Token;
        bool solar = _solar.ButtonPressed;
        bool lunar = _lunar.ButtonPressed;
        ZodiacSettings zodiac = _zodiac;
        _startedMs = Godot.Time.GetTicksMsec();
        _task = Task.Run(() => new EclipseSearch(ephemeris).Find(start, end, solar, lunar, zodiac, token), token);
        _search.Text = "Cancelar";
        _summary.Text = "Buscando eclipses…";
        _summary.RemoveThemeColorOverride("font_color");
    }

    private void OnSearchFinished()
    {
        Task<Eclipse[]> task = _task!;
        _task = null;
        _search.Text = "Buscar";
        if (task.IsCanceled)
        {
            _summary.Text = "Búsqueda cancelada.";
            return;
        }

        if (task.Exception?.InnerException is Exception ex)
        {
            ShowError(ex is EphemerisException or ArgumentException ? ex.Message : "Error inesperado: " + ex.Message);
            return;
        }

        ShowResult(task.Result, (Godot.Time.GetTicksMsec() - _startedMs) / 1000.0);
    }

    private void ShowResult(Eclipse[] eclipses, double seconds)
    {
        _eclipses = eclipses;
        _table.SetEclipses(eclipses);
        int solar = 0, total = 0;
        foreach (Eclipse e in eclipses)
        {
            if (e.Kind == EclipseKind.Solar) solar++;
            if (e.Type is EclipseType.Total or EclipseType.Hybrid) total++;
        }

        _summary.RemoveThemeColorOverride("font_color");
        _summary.Text = eclipses.Length.ToString("N0", Es) + " eclipses · " + solar.ToString("N0", Es) + " solares, " +
                        (eclipses.Length - solar).ToString("N0", Es) + " lunares · " + total.ToString("N0", Es) +
                        " totales o híbridos · " + seconds.ToString("0.0", Es) + " s";
        _detail.Text = eclipses.Length == 0 ? "Sin eclipses en el rango." : "Elige un eclipse para ver sus contactos.";
    }

    private void ShowError(string message)
    {
        _summary.Text = message;
        _summary.AddThemeColorOverride("font_color", InstrumentTheme.Error);
    }

    private void OnRowChosen(int index)
    {
        Eclipse e = _eclipses[index];
        _detail.Text = Detail(e);
        EclipseChosen?.Invoke(e.MaximumJd);
    }

    /// <summary>Contactos del eclipse elegido (acción del usuario: asigna).</summary>
    private static string Detail(in Eclipse e)
    {
        bool solar = e.Kind == EclipseKind.Solar;
        string text = (solar ? "Solar " : "Lunar ") + EclipseText.Type(e.Type).ToLowerInvariant() +
                      (solar && e.Type != EclipseType.Partial && !e.IsCentral ? " no central" : "") + " · Saros " +
                      e.SarosSeries + "/" + e.SarosMember + " · UT: " + (solar ? "inicio parcial " : "penumbra ") +
                      Clock(e.BeginJd);
        if (!solar && !double.IsNaN(e.PartialBeginJd)) text += " · umbra " + Clock(e.PartialBeginJd);
        if (!double.IsNaN(e.TotalBeginJd))
            text += (solar ? " · fase central " : " · totalidad ") + Clock(e.TotalBeginJd) + "–" + Clock(e.TotalEndJd) +
                    " (" + ((e.TotalEndJd - e.TotalBeginJd) * 1440).ToString("0.0", Es) + " min)";
        text += " · máximo " + Clock(e.MaximumJd);
        if (!solar && !double.IsNaN(e.PartialEndJd)) text += " · sale de la umbra " + Clock(e.PartialEndJd);
        text += " · fin " + Clock(e.EndJd);
        if (solar)
            text += " · máximo en " + AstroText.Coordinates(e.MaximumLatitude, e.MaximumLongitude, 2) + ", magnitud " +
                    e.Magnitude.ToString("0.0000", Es);
        else
            text += " · magnitud umbral " + e.Magnitude.ToString("0.0000", Es) + ", penumbral " +
                    e.PenumbralMagnitude.ToString("0.0000", Es);
        return text;
    }

    private static string Clock(double jd)
    {
        Span<char> buffer = stackalloc char[20];
        int n = CharFormat.WriteDateTime(jd, buffer);
        return new string(buffer[11..n]);
    }

    private bool TryReadRange(out double start, out double end, out string? error)
    {
        end = double.NaN;
        if (!TryParseDate(_from.Text, out start) || !TryParseDate(_to.Text, out end))
        {
            error = "Fecha no válida. Formato: AAAA-MM-DD (UT).";
            return false;
        }

        error = end <= start ? "La fecha final debe ser posterior a la inicial." :
            end - start > EclipseSearch.MaxSpanDays ? "El rango máximo es de 200 años." : null;
        return error is null;
    }

    private int FirstAfter(double jd)
    {
        Eclipse[] eclipses = _eclipses;
        int lo = 0;
        int hi = eclipses.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >>> 1;
            if (eclipses[mid].MaximumJd < jd) lo = mid + 1;
            else hi = mid;
        }

        return lo < eclipses.Length ? lo : -1;
    }

    private static Button Toggle(string text, string tooltip) => new()
    {
        Text = text, TooltipText = tooltip, ToggleMode = true, ButtonPressed = true, FocusMode = FocusModeEnum.None,
    };

    private static LineEdit DateField() => new()
    {
        CustomMinimumSize = new Vector2(112, 0),
        PlaceholderText = "AAAA-MM-DD",
        TooltipText = "Fecha UT (AAAA-MM-DD). Rango máximo: 200 años dentro de 1201–2399.",
    };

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
