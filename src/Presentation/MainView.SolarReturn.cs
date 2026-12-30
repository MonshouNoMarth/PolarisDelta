using System;
using System.Globalization;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Timeline;

namespace PolarisDelta.Presentation;

/// <summary>
/// Módulo «Revoluciones»: carta fija del instante en que el Sol vuelve a su longitud natal en el año elegido (revolución
/// solar) o la Luna a la suya (revolución lunar, una cada ~27,3 días), en el lugar de nacimiento o relocalizada en la
/// ciudad de Ciudad, sola o como bi-rueda sobre la natal. Todo se calcula en acciones del usuario; el bucle por frame
/// solo redibuja.
/// </summary>
public partial class MainView
{
    private const int MaxReturnYear = 2399;

    private readonly ChartFrame _returnFrame = new();
    private SolarReturn? _solarReturn;
    private LunarReturn? _lunarReturn;
    private bool _returnLunar;

    /// <summary>Instante cuya revolución lunar en curso se muestra; NaN = el instante mostrado al entrar.</summary>
    private double _lunarAnchorJd = double.NaN;
    private Label _returnLabel = null!;
    private Button _returnPrev = null!;
    private Button _returnNext = null!;
    private Button _returnSunButton = null!;
    private Button _returnMoonButton = null!;
    private int _returnYear = int.MinValue;
    private bool _returnRelocated;
    private bool _returnOverNatal;
    private string _returnLocalText = string.Empty;
    private Control[] _returnControls = [];
    private LineEdit _returnYearInput = null!;
    private Button _returnRelocatedButton = null!;
    private Button _returnOverNatalButton = null!;

    /// <summary>Carta fija: el tiempo no corre (Natal y Revolución solar).</summary>
    private static bool IsFixed(AppModule module) => module is AppModule.Natal or AppModule.SolarReturn;

    /// <summary>Módulos que trabajan sobre la carta natal elegida.</summary>
    private static bool IsPersonal(AppModule module) =>
        module is AppModule.Natal or AppModule.Transits or AppModule.SolarReturn or AppModule.Progressions;

    /// <summary>La revolución solar se levanta en la ciudad de Ciudad y no en el lugar de nacimiento.</summary>
    private bool ReturnInCity => _module == AppModule.SolarReturn && _returnRelocated;

    private void SetupSolarReturn()
    {
        _returnYearInput = GetNode<LineEdit>("%ReturnYear");
        _returnRelocatedButton = GetNode<Button>("%ReturnRelocated");
        _returnOverNatalButton = GetNode<Button>("%ReturnOverNatal");
        _returnLabel = GetNode<Label>("%ReturnLabel");
        _returnPrev = GetNode<Button>("%ReturnPrev");
        _returnNext = GetNode<Button>("%ReturnNext");
        _returnSunButton = GetNode<Button>("%ReturnSun");
        _returnMoonButton = GetNode<Button>("%ReturnMoon");
        _returnControls =
        [
            GetNode<Control>("%ReturnSep"), _returnSunButton, _returnMoonButton, _returnLabel, _returnPrev,
            _returnYearInput, _returnNext, _returnRelocatedButton, _returnOverNatalButton,
        ];
        var kind = new ButtonGroup();
        _returnSunButton.ButtonGroup = kind;
        _returnMoonButton.ButtonGroup = kind;
        _returnSunButton.Pressed += () => SetReturnLunar(false);
        _returnMoonButton.Pressed += () => SetReturnLunar(true);
        _returnPrev.Pressed += () => StepReturn(-1);
        _returnNext.Pressed += () => StepReturn(1);
        _returnYearInput.TextSubmitted += text =>
        {
            _returnYearInput.ReleaseFocus();
            if (_returnLunar)
            {
                SubmitLunarDate(text);
            }
            else if (int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int year))
            {
                SetReturnYear(year);
            }
            else
            {
                _returnYearInput.Text = _returnYear.ToString(CultureInfo.InvariantCulture);
                ShowError("Año no válido.");
            }
        };
        UpdateReturnKind();
        _returnRelocatedButton.Toggled += on =>
        {
            _returnRelocated = on;
            if (_module == AppModule.SolarReturn) SetModule(_module);
        };
        _returnOverNatalButton.Toggled += on =>
        {
            _returnOverNatal = on;
            if (_module == AppModule.SolarReturn) SetModule(_module);
        };
    }

    private void SetReturnYear(int year)
    {
        _returnYear = year;
        if (_module == AppModule.SolarReturn) SetModule(_module);
    }

    private void SetReturnLunar(bool lunar)
    {
        if (_returnLunar == lunar) return;
        _returnLunar = lunar;
        UpdateReturnKind();
        if (_module == AppModule.SolarReturn) SetModule(_module);
    }

    /// <summary>Rótulos y ayudas de los controles según sea la revolución solar o la lunar.</summary>
    private void UpdateReturnKind()
    {
        _returnLabel.Text = _returnLunar ? "Fecha" : "Año";
        _returnYearInput.CustomMinimumSize = new Vector2(_returnLunar ? 132 : 72, 0);
        _returnYearInput.TooltipText = _returnLunar
            ? "Fecha de la revolución lunar mostrada (AAAA-MM-DD)\nEscribe una fecha e Intro: la revolución lunar en curso ese día"
            : "Año del cumpleaños cuya revolución solar se calcula\nIntro: calcular";
        _returnPrev.TooltipText = _returnLunar ? "Revolución lunar anterior (~27,3 días antes)" : "Revolución solar del año anterior";
        _returnNext.TooltipText = _returnLunar ? "Revolución lunar siguiente (~27,3 días después)" : "Revolución solar del año siguiente";
    }

    /// <summary>Revolución anterior o siguiente: un año en la solar, una vuelta de la Luna en la lunar.</summary>
    private void StepReturn(int direction)
    {
        if (!_returnLunar)
        {
            SetReturnYear(_returnYear + direction);
            return;
        }

        // Entre dos revoluciones lunares pasan de 26,8 a 27,9 días: un día antes de la mostrada sigue en curso la anterior,
        // y 28 días después ya ha llegado la siguiente y aún no la que la sigue.
        if (_lunarReturn is not null) _lunarAnchorJd = _lunarReturn.JulianDayUt + (direction < 0 ? -1.0 : 28.0);
        if (_module == AppModule.SolarReturn) SetModule(_module);
    }

    /// <summary>Fecha escrita (AAAA-MM-DD, en la hora civil del lugar): se muestra la revolución lunar en curso al acabar ese día.</summary>
    private void SubmitLunarDate(string text)
    {
        if (!DateTime.TryParseExact(text.Trim(), ["yyyy-M-d", "yyyy-M"], CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime date) || EphemerisHost.Service is not EphemerisService service)
        {
            if (_lunarReturn is not null) _returnYearInput.Text = _returnLocalText[..10];
            ShowError("Fecha no válida: escribe AAAA-MM-DD.");
            return;
        }

        try
        {
            DateTime endOfDay = DateTime.SpecifyKind(date.AddDays(1).AddSeconds(-1), DateTimeKind.Utc);
            _lunarAnchorJd = service.UtcToJulianDayUt(endOfDay - ReturnOffset(endOfDay));
        }
        catch (Exception ex) when (ex is ArgumentException or EphemerisException)
        {
            ShowError("Fecha no válida: " + ex.Message);
            return;
        }

        if (_module == AppModule.SolarReturn) SetModule(_module);
    }

    /// <summary>
    /// Calcula la revolución lunar en curso en el instante elegido sobre <see cref="_natal"/> (ya calculada) y la deja en
    /// <see cref="_returnFrame"/>. Acción del usuario: puede asignar.
    /// </summary>
    /// <returns>El mensaje de error, o <c>null</c>.</returns>
    private string? RecalculateLunarReturn()
    {
        if (EphemerisHost.Calculator is not ChartCalculator calculator || _natal is null)
            return "Swiss Ephemeris no está inicializado.";

        // Primera vez: la revolución en curso en el instante mostrado. Nunca antes del nacimiento ni fuera de las efemérides.
        if (double.IsNaN(_lunarAnchorJd)) _lunarAnchorJd = _jd;
        _lunarAnchorJd = Math.Clamp(_lunarAnchorJd, Math.Min(_natal.JulianDayUt, MaxJd), MaxJd);
        try
        {
            var personal = new PersonalModule(calculator);
            GeoLocation? place = _returnRelocated ? _city.Location : null;
            int index = personal.LunarReturnIndexAt(_natal, _lunarAnchorJd);
            _lunarReturn = personal.LunarReturn(_natal, index, place, _houseSystem);
            ShowReturnChart(calculator, _lunarReturn.Chart);
            _returnYearInput.Text = _returnLocalText[..10];
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or EphemerisException)
        {
            _lunarReturn = null;
            _returnLocalText = string.Empty;
            return "Revolución lunar: " + ex.Message;
        }
    }

    /// <summary>Copia la carta de la revolución a <see cref="_returnFrame"/> (sola o sobre la natal) y anota su hora civil.</summary>
    private void ShowReturnChart(ChartCalculator calculator, Chart chart)
    {
        ZodiacSettings zodiac = chart.Request.Zodiac;
        double ayanamsa = zodiac.IsSidereal ? calculator.Ephemeris.GetAyanamsa(chart.JulianDayUt, zodiac.Ayanamsa) : 0;
        if (_returnOverNatal) _returnFrame.CopyOver(chart, _natalFrame, ayanamsa);
        else _returnFrame.CopyFrom(chart, ayanamsa);
        _returnLocalText = ReturnLocalText(UtcSecond(chart.JulianDayUt));
    }

    /// <summary>
    /// Calcula la revolución solar del año elegido sobre <see cref="_natal"/> (ya calculada) y la deja en
    /// <see cref="_returnFrame"/>. Acción del usuario: puede asignar.
    /// </summary>
    /// <returns>El mensaje de error, o <c>null</c>.</returns>
    private string? RecalculateSolarReturn()
    {
        if (_returnLunar) return RecalculateLunarReturn();
        if (EphemerisHost.Calculator is not ChartCalculator calculator || _natal is null)
            return "Swiss Ephemeris no está inicializado.";

        int birthYear = _chart.BirthLocal.Year;
        if (_returnYear == int.MinValue)
        {
            // Primera vez: la del año del instante mostrado.
            JulianDate.FromJulianDay(_jd, out int year, out _, out _, out _, out _, out _);
            _returnYear = year;
        }

        _returnYear = Math.Clamp(_returnYear, birthYear, Math.Max(birthYear, MaxReturnYear));
        _returnYearInput.Text = _returnYear.ToString(CultureInfo.InvariantCulture);
        try
        {
            GeoLocation? place = _returnRelocated ? _city.Location : null;
            _solarReturn = new PersonalModule(calculator).SolarReturn(_natal, _returnYear - birthYear, place, _houseSystem);
            ShowReturnChart(calculator, _solarReturn.Chart);
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or EphemerisException)
        {
            _solarReturn = null;
            _returnLocalText = string.Empty;
            return "Revolución solar de " + _returnYear.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message;
        }
    }

    /// <summary>Instante de la revolución en la hora civil del lugar donde se levanta (con segundos).</summary>
    private string ReturnLocalText(DateTime utc)
    {
        string zone = _returnRelocated ? _city.TimeZoneId : _chart.TimeZoneId;
        try
        {
            CivilZone.Find(CivilTime.IsLocalMeanTime(zone) ? "UTC" : zone);
            return Seconds(utc.Add(ReturnOffset(utc))) + " " + zone;
        }
        catch (TimeZoneNotFoundException)
        {
            return Seconds(utc) + " UTC";
        }
    }

    /// <summary>Desfase de la hora civil del lugar donde se levanta la revolución en ese instante (0 si la zona no existe).</summary>
    private TimeSpan ReturnOffset(DateTime utc)
    {
        string zone = _returnRelocated ? _city.TimeZoneId : _chart.TimeZoneId;
        double longitude = _returnRelocated ? _city.Longitude : _chart.Longitude;
        try
        {
            return CivilTime.IsLocalMeanTime(zone)
                ? TimeSpan.FromSeconds(Math.Round(longitude * 240.0, MidpointRounding.AwayFromZero))
                : CivilZone.Find(zone).OffsetAt(utc);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeSpan.Zero;
        }
    }

    private static string Seconds(DateTime instant) => instant.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>Instante UTC de un JD al segundo, con el mismo redondeo que la cabecera de la tabla.</summary>
    private static DateTime UtcSecond(double jd)
    {
        JulianDate.FromJulianDay(jd, out int y, out int mo, out int d, out int h, out int mi, out int sec);
        return new DateTime(y, mo, d, h, mi, sec, DateTimeKind.Utc);
    }

    private string ReturnPlaceName() => _returnRelocated ? _city.Name : _chart.PlaceName;

    private string SolarReturnTitle() =>
        (_returnLunar
            ? "PERSONAL · REVOLUCIÓN LUNAR" + (_lunarReturn is null ? string.Empty : " n.º " + _lunarReturn.Index.ToString(CultureInfo.InvariantCulture))
            : "PERSONAL · REVOLUCIÓN SOLAR " + _returnYear.ToString(CultureInfo.InvariantCulture)) +
        (_returnOverNatal ? "   sobre natal de " : "   ") + _chart.Name + " · " + ReturnPlaceName() + "  " + _returnLocalText;

    private string SolarReturnStatus()
    {
        if (_returnLunar ? _lunarReturn is null : _solarReturn is null) return string.Empty;
        return (_returnLunar
                   ? "Revolución lunar n.º " + _lunarReturn!.Index.ToString(CultureInfo.InvariantCulture) + ": la Luna vuelve"
                   : "Revolución solar n.º " + _solarReturn!.Age.ToString(CultureInfo.InvariantCulture) + ": el Sol vuelve") +
               " a su longitud natal (" + (_mode == ZodiacMode.Sidereal ? "sideral" : "tropical") + ") el " +
               Seconds(UtcSecond(_returnLunar ? _lunarReturn!.JulianDayUt : _solarReturn!.JulianDayUt)) + " UTC. Casas " +
               (_returnOverNatal ? "natales (bi-rueda: natal dentro, revolución fuera)"
                   : _returnRelocated ? "en " + _city.Name + " (relocalizada)" : "en el lugar de nacimiento") + "." +
               SampleHint();
    }

    /// <summary>Revolución solar de un año, sola o sobre la natal (verificación y capturas).</summary>
    internal void VerifySolarReturn(int year, bool overNatal)
    {
        _returnYear = year;
        _returnLunar = false;
        _returnSunButton.ButtonPressed = true;
        UpdateReturnKind();
        _returnOverNatal = overNatal;
        _returnOverNatalButton.SetPressedNoSignal(overNatal);
        SetModule(AppModule.SolarReturn);
    }

    /// <summary>Revolución lunar en curso en el instante mostrado, sola o sobre la natal (verificación y capturas).</summary>
    internal void VerifyLunarReturn(bool overNatal)
    {
        _returnLunar = true;
        _returnMoonButton.ButtonPressed = true;
        UpdateReturnKind();
        _lunarAnchorJd = double.NaN;
        _returnOverNatal = overNatal;
        _returnOverNatalButton.SetPressedNoSignal(overNatal);
        SetModule(AppModule.SolarReturn);
    }
}
