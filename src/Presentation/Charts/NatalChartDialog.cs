using System;
using System.Globalization;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Geo;
using PolarisDelta.Core.Storage;
using PolarisDelta.Presentation.Places;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Charts;

/// <summary>
/// Formulario de carta natal: nombre, fecha y hora civil, lugar (buscador del catálogo) y, editables, latitud,
/// longitud, altitud y zona IANA. Mientras se escribe muestra la conversión a UTC con el desfase histórico de la
/// zona, o el motivo por el que no es válida.
/// </summary>
/// <remarks>Se construye en código una vez (en <c>_Ready</c> de la escena principal) y se reutiliza.</remarks>
public partial class NatalChartDialog : ConfirmationDialog
{
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"];
    private static readonly string[] TimeFormats = ["HH:mm", "H:mm", "HH:mm:ss", "H:mm:ss"];

    private LineEdit _name = null!;
    private LineEdit _date = null!;
    private LineEdit _time = null!;
    private CheckBox _julian = null!;
    private PlacePicker _place = null!;
    private LineEdit _latitude = null!;
    private LineEdit _longitude = null!;
    private LineEdit _altitude = null!;
    private LineEdit _zone = null!;
    private Label _feedback = null!;
    private Label _dstLabel = null!;
    private OptionButton _dst = null!;

    private PlaceCatalog? _catalog;
    private long _id;
    private int _geonameId;
    private string _countryCode = string.Empty;
    private string _placeName = string.Empty;
    private bool _filling;

    /// <summary>El usuario aceptó una carta válida. Quien la guarde llama a <see cref="Close"/> o a
    /// <see cref="ShowError"/>.</summary>
    public event Action<SavedChart>? Submitted;

    public override void _Ready()
    {
        Title = "Carta natal";
        OkButtonText = "Guardar";
        CancelButtonText = "Cancelar";
        DialogHideOnOk = false;
        Exclusive = true;
        Unresizable = false;
        MinSize = new Vector2I(640, 0);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 6);

        _name = Field(grid, "Nombre", "Nombre de la carta");
        _name.MaxLength = SavedChart.MaxNameLength;
        _date = Field(grid, "Fecha", "AAAA-MM-DD");
        AddLabel(grid, "Calendario");
        _julian = new CheckBox
        {
            Text = "Fecha en calendario juliano (se guarda convertida al gregoriano)",
            FocusMode = Control.FocusModeEnum.None,
        };
        grid.AddChild(_julian);
        _time = Field(grid, "Hora civil", "HH:mm o HH:mm:ss (hora local del lugar)");
        // Solo visible si la hora se repite en la zona al salir del horario de verano.
        _dstLabel = new Label { Text = "Hora repetida", ThemeTypeVariation = "DimLabel", Visible = false };
        grid.AddChild(_dstLabel);
        _dst = new OptionButton { Visible = false, FocusMode = Control.FocusModeEnum.None };
        _dst.AddItem("— elige: la hora se repite al salir del horario de verano", (int)AmbiguousTimePolicy.Reject);
        _dst.AddItem("Horario de verano (primera vez)", (int)AmbiguousTimePolicy.PreferDaylightTime);
        _dst.AddItem("Horario estándar (segunda vez)", (int)AmbiguousTimePolicy.PreferStandardTime);
        grid.AddChild(_dst);

        AddLabel(grid, "Ciudad · país");
        _place = new PlacePicker { Mode = PlacePickerMode.City, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddChild(_place);

        _latitude = Field(grid, "Latitud", "grados decimales, norte +  (p. ej. 40.4165)");
        _longitude = Field(grid, "Longitud", "grados decimales, este +  (p. ej. -3.7026)");
        _altitude = Field(grid, "Altitud (m)", "0");
        _zone = Field(grid, "Zona IANA", "p. ej. Europe/Madrid, o LMT (hora local media del lugar)");

        _feedback = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(600, 0),
        };

        var layout = new VBoxContainer();
        layout.AddThemeConstantOverride("separation", 10);
        layout.AddChild(grid);
        layout.AddChild(new HSeparator());
        layout.AddChild(_feedback);
        AddChild(layout);

        _place.PlaceChosen += OnPlaceChosen;
        foreach (LineEdit edit in new[] { _name, _date, _time, _altitude, _zone })
            edit.TextChanged += _ => Refresh();
        _julian.Toggled += _ => Refresh();
        _dst.ItemSelected += _ => Refresh();
        _latitude.TextChanged += _ => OnCoordinatesEdited();
        _longitude.TextChanged += _ => OnCoordinatesEdited();
        Confirmed += OnConfirmed;
        RegisterTextEnter(_name);
        RegisterTextEnter(_time);
    }

    public void SetCatalog(PlaceCatalog catalog)
    {
        _catalog = catalog;
        _place.SetCatalog(catalog);
    }

    /// <summary>Abre el formulario vacío (carta nueva) o con una carta existente.</summary>
    public void Open(SavedChart? existing)
    {
        _filling = true;
        _julian.SetPressedNoSignal(false);
        _dst.Select(_dst.GetItemIndex((int)(existing?.Ambiguity ?? AmbiguousTimePolicy.Reject)));
        if (existing is SavedChart c)
        {
            Title = "Editar carta natal";
            _id = c.Id;
            _name.Text = c.Name;
            _date.Text = c.BirthLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            _time.Text = c.BirthLocal.ToString(c.BirthLocal.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture);
            SetPlace(c.PlaceName, c.GeonameId, c.CountryCode);
            _latitude.Text = Number(c.Latitude, "F5");
            _longitude.Text = Number(c.Longitude, "F5");
            _altitude.Text = Number(c.AltitudeMeters, "0.#");
            _zone.Text = c.TimeZoneId;
        }
        else
        {
            Title = "Nueva carta natal";
            _id = 0;
            foreach (LineEdit edit in new[] { _name, _date, _time, _latitude, _longitude, _zone })
                edit.Text = string.Empty;
            _altitude.Text = "0";
            SetPlace(string.Empty, 0, string.Empty);
        }

        _filling = false;
        Refresh();
        PopupCentered();
        _name.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void ShowError(string message)
    {
        _feedback.Text = message;
        _feedback.AddThemeColorOverride("font_color", InstrumentTheme.Error);
    }

    public void Close() => Hide();

    private void OnPlaceChosen(int index)
    {
        if (_catalog is null) return;
        ref readonly PlaceEntry p = ref _catalog[index];
        _filling = true;
        _latitude.Text = Number(p.Latitude, "F5");
        _longitude.Text = Number(p.Longitude, "F5");
        _zone.Text = p.TimeZoneId;
        _filling = false;
        SetPlace(_catalog.Describe(index), p.GeonameId, p.CountryCode);
        Refresh();
        _time.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Coordenadas corregidas a mano: el lugar deja de ser el del catálogo.</summary>
    private void OnCoordinatesEdited()
    {
        if (_filling) return;
        _geonameId = 0;
        Refresh();
    }

    private void SetPlace(string name, int geonameId, string countryCode)
    {
        _placeName = name;
        _geonameId = geonameId;
        _countryCode = countryCode;
        _place.ShowValue(name);
    }

    private void OnConfirmed()
    {
        if (!TryBuild(out SavedChart chart, out string message))
        {
            ShowError(message);
            return;
        }

        Submitted?.Invoke(chart);
    }

    private void Refresh()
    {
        if (_filling) return;
        if (!TryBuild(out SavedChart chart, out string message))
        {
            // Mientras el formulario está a medio rellenar el aviso es tenue; al pulsar Guardar se marca en rojo.
            _feedback.Text = message;
            _feedback.AddThemeColorOverride("font_color", InstrumentTheme.TextDim);
            return;
        }

        DateTime utc = chart.ToBirthData().ToUtc();
        TimeSpan offset = chart.BirthLocal - DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
        _feedback.Text = "UTC " + utc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "   (desfase " +
                         (offset < TimeSpan.Zero ? "−" : "+") + offset.Duration().ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture) +
                         (CivilTime.IsLocalMeanTime(chart.TimeZoneId)
                             ? ", hora local media por longitud)"
                             : " en " + chart.TimeZoneId + ", reglas históricas)");
        if (_julian.ButtonPressed)
            _feedback.Text += "   Gregoriano: " + chart.BirthLocal.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (chart.Ambiguity != AmbiguousTimePolicy.Reject)
            _feedback.Text += chart.Ambiguity == AmbiguousTimePolicy.PreferDaylightTime
                ? "   Hora repetida: horario de verano."
                : "   Hora repetida: horario estándar.";
        _feedback.AddThemeColorOverride("font_color", InstrumentTheme.Accent);
    }

    private bool TryBuild(out SavedChart chart, out string message)
    {
        chart = default;
        DateTime date;
        if (_julian.ButtonPressed)
        {
            // En juliano existen días que el gregoriano no tiene (p. ej. 1700-02-29): se leen como números.
            string[] parts = _date.Text.Trim().Split('-');
            if (parts.Length != 3 || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int jy) ||
                !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int jm) ||
                !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int jd))
            {
                message = "Fecha: usa AAAA-MM-DD (p. ej. 1492-10-12).";
                return false;
            }

            try
            {
                date = JulianDate.JulianCalendarToGregorian(jy, jm, jd);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                message = ex.Message;
                return false;
            }
        }
        else if (!DateTime.TryParseExact(_date.Text.Trim(), DateFormats, CultureInfo.InvariantCulture,
                     DateTimeStyles.None, out date))
        {
            message = "Fecha: usa AAAA-MM-DD (p. ej. 1990-06-15).";
            return false;
        }

        if (!DateTime.TryParseExact(_time.Text.Trim(), TimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out DateTime time))
        {
            message = "Hora: usa HH:mm o HH:mm:ss en hora civil local (p. ej. 22:10).";
            return false;
        }

        if (!TryNumber(_latitude.Text, out double lat) || !TryNumber(_longitude.Text, out double lon))
        {
            message = "Elige una ciudad o escribe latitud y longitud en grados decimales.";
            return false;
        }

        string altitudeText = _altitude.Text.Trim();
        double alt = 0;
        if (altitudeText.Length > 0 && !TryNumber(altitudeText, out alt))
        {
            message = "Altitud: número en metros.";
            return false;
        }

        DateTime local = date.Date + time.TimeOfDay;
        bool ambiguous = CivilTime.IsAmbiguous(local, _zone.Text);
        _dstLabel.Visible = ambiguous;
        _dst.Visible = ambiguous;
        var ambiguity = ambiguous ? (AmbiguousTimePolicy)_dst.GetSelectedId() : AmbiguousTimePolicy.Reject;

        string place = _geonameId != 0 && _placeName.Length > 0
            ? _placeName
            : AstroText.Coordinates(lat, lon, 2) + (_placeName.Length > 0 ? " (cerca de " + _placeName + ")" : string.Empty);
        chart = new SavedChart(_id, _name.Text.Trim(), local, _zone.Text.Trim(), place,
            _geonameId != 0 ? _countryCode : string.Empty, lat, lon, alt, _geonameId, ambiguity);
        string? error = chart.Validate();
        message = error ?? string.Empty;
        return error is null;
    }

    /// <summary>Acepta punto o coma decimal.</summary>
    private static bool TryNumber(string text, out double value) =>
        double.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) &&
        double.IsFinite(value);

    private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

    private static LineEdit Field(GridContainer grid, string label, string placeholder)
    {
        AddLabel(grid, label);
        var edit = new LineEdit
        {
            PlaceholderText = placeholder,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(420, 0),
        };
        grid.AddChild(edit);
        return edit;
    }

    private static void AddLabel(GridContainer grid, string text) =>
        grid.AddChild(new Label { Text = text, ThemeTypeVariation = "DimLabel" });
}
