using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Stars;

/// <summary>
/// Lista de todas las estrellas fijas de <c>sefstars.txt</c> dibujada en <see cref="_Draw"/> (rejilla monoespaciada,
/// celdas no nodo): nombre, designación, magnitud, signo y ° ' ", longitud 360°, latitud, declinación y el cuerpo de la
/// carta en conjunción con orbe ≤ 1°. En bi-rueda hay tres columnas: tránsitos y natal con las estrellas del instante
/// mostrado («☌ tráns», «☌ n.hoy») y natal con las estrellas en el instante del nacimiento («☌ n.nac»). Las Estrellas Reales de Persia se resaltan.
/// </summary>
/// <remarks>
/// Zero-GC: nombres y designaciones se preparan una vez al recibir el catálogo; el orden, el filtro y las conjunciones
/// se recalculan en arrays preasignados cuando cambia el instante de la carta (cada frame al reproducir), y solo se
/// formatean las filas visibles en un <c>char[]</c> reutilizado.
/// </remarks>
public partial class StarTable2D : Control
{
    private const int FontSizeBase = 13;
    private const float Pad = 10;
    private const int NameWidth = 18;
    private const int DesignationWidth = 8;

    // Columnas (en caracteres).
    private const int ColDesignation = 19;
    private const int ColMagnitude = 28;
    private const int ColSign = 34;
    private const int ColLongitude = 46;
    private const int ColLatitude = 56;
    private const int ColDeclination = 67;
    private const int ColChart = 78;

    // En bi-rueda no hay columna de designación (está en el detalle) y caben tres columnas de conjunción.
    private const int BiWheelShift = 9;
    private const int ColTransit = 69;
    private const int ColNatalNow = 78;
    private const int ColNatalBirth = 87;

    private readonly char[] _line = new char[96];
    private Font _font = null!;
    private float _advance;
    private float _lineHeight;
    private float _ascent;
    private VScrollBar _scroll = null!;

    private FixedStarCatalog? _catalog;
    private string[] _names = [];
    private string[] _designations = [];
    private FixedStarSky? _sky;
    private FixedStarSky? _birthSky;
    private ChartFrame? _frame;
    private ChartFrame? _natal;
    private bool[]? _textMatch;
    private StarSortOrder _order;
    private bool _conjunctionsOnly;

    // Por índice del catálogo (preasignados al recibir el catálogo).
    private int[] _rows = [];
    private int[] _chartBody = [];
    private double[] _chartOrb = [];
    private int[] _natalBody = [];
    private double[] _natalOrb = [];
    private int[] _birthBody = [];
    private double[] _birthOrb = [];

    private int _rowCount;
    private int _conjunctionCount;
    private int _first;
    private int _selected = -1;
    private bool _dirty = true;
    private double _frameJd = double.NaN;
    private double _natalJd = double.NaN;
    private double _currentJd = double.NaN;

    /// <summary>El usuario eligió una estrella (índice del catálogo).</summary>
    public event Action<int>? StarChosen;

    public int DrawCount { get; private set; }

    /// <summary>Filas que pasan el filtro (para la exportación).</summary>
    internal ReadOnlySpan<int> Rows => _rows.AsSpan(0, _rowCount);

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        _advance = _font.GetCharSize('0', FontSizeBase).X;
        _lineHeight = MathF.Ceiling(_font.GetHeight(FontSizeBase) + 3);
        _ascent = _font.GetAscent(FontSizeBase);
        MouseFilter = MouseFilterEnum.Stop;
        FocusMode = FocusModeEnum.Click;
        ClipContents = true;
        CustomMinimumSize = new Vector2(0, _lineHeight * 6);

        _scroll = new VScrollBar { Step = 1, Visible = false };
        _scroll.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        _scroll.OffsetLeft = -10;
        AddChild(_scroll);
        _scroll.ValueChanged += OnScrolled;
        Resized += OnResized;
    }

    /// <summary>Catálogo (acción puntual: prepara nombres, designaciones y buffers).</summary>
    public void SetCatalog(FixedStarCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (ReferenceEquals(catalog, _catalog)) return;
        _catalog = catalog;
        int n = catalog.Count;
        _names = new string[n];
        _designations = new string[n];
        for (int i = 0; i < n; i++)
        {
            FixedStarEntry e = catalog[i];
            string designation = AstroText.StarDesignation(e.Nomenclature);
            _names[i] = Fit(e.Name.Length > 0 ? e.Name : designation, NameWidth);
            _designations[i] = Fit(designation, DesignationWidth);
        }

        _rows = new int[n];
        _chartBody = new int[n];
        _chartOrb = new double[n];
        _natalBody = new int[n];
        _natalOrb = new double[n];
        _birthBody = new int[n];
        _birthOrb = new double[n];
        _sky = null;
        _birthSky = null;
        _selected = -1;
        _dirty = true;
    }

    /// <summary>Posiciones nuevas (sin asignaciones).</summary>
    public void SetSky(FixedStarSky sky)
    {
        _sky = sky;
        _dirty = true;
    }

    /// <summary>
    /// Posiciones de las estrellas en el instante de la natal (bi-rueda): dan la conjunción natal propiamente dicha,
    /// aparte de la de las estrellas del instante mostrado sobre los puntos natales. Sin asignaciones.
    /// </summary>
    public void SetBirthSky(FixedStarSky? sky)
    {
        _birthSky = sky;
        _dirty = true;
    }

    /// <summary>Carta de la vista y natal de referencia (bi-rueda) con las que se buscan conjunciones.</summary>
    public void SetCharts(ChartFrame? frame, ChartFrame? natal)
    {
        _frame = frame;
        _natal = natal;
        _dirty = true;
    }

    public void SetOrder(StarSortOrder order)
    {
        _order = order;
        _dirty = true;
    }

    public void SetConjunctionsOnly(bool value)
    {
        _conjunctionsOnly = value;
        _dirty = true;
    }

    /// <summary>Filtro de texto por índice del catálogo; null = todas.</summary>
    public void SetTextFilter(bool[]? matches)
    {
        _textMatch = matches;
        _dirty = true;
    }

    /// <summary>Por frame: rehace orden, filtro y conjunciones si cambió algo. Sin asignaciones.</summary>
    public void Update(double currentJd)
    {
        double frameJd = _frame?.JulianDayUt ?? double.NaN;
        double natalJd = _natal?.JulianDayUt ?? double.NaN;
        if (!_dirty && frameJd.Equals(_frameJd) && natalJd.Equals(_natalJd))
        {
            if (!currentJd.Equals(_currentJd))
            {
                _currentJd = currentJd;
                QueueRedraw(); // cabecera: posiciones al día del cálculo frente al instante mostrado
            }

            return;
        }

        _dirty = false;
        _frameJd = frameJd;
        _natalJd = natalJd;
        _currentJd = currentJd;
        Rebuild();
        QueueRedraw();
    }

    private void Rebuild()
    {
        _rowCount = 0;
        _conjunctionCount = 0;
        FixedStarSky? sky = _sky;
        FixedStarCatalog? catalog = _catalog;
        if (sky is null || catalog is null || !ReferenceEquals(sky.Catalog, catalog))
        {
            UpdateScrollBar();
            return;
        }

        ReadOnlySpan<double> longitudes = sky.Longitudes;
        ReadOnlySpan<bool> available = sky.Available;
        ReadOnlySpan<BodyPosition> chart = _frame is null ? default : _frame.Positions;
        ReadOnlySpan<BodyPosition> natal = _natal is null ? default : _natal.Positions;
        FixedStarSky? birth = _natal is not null && _birthSky is not null && ReferenceEquals(_birthSky.Catalog, catalog)
            ? _birthSky
            : null;
        int[] order = _order switch
        {
            StarSortOrder.Magnitude => catalog.ByMagnitude,
            StarSortOrder.Name => catalog.ByName,
            _ => sky.ByLongitude,
        };

        for (int k = 0; k < order.Length; k++)
        {
            int i = order[k];
            if (!available[i]) continue;
            _chartBody[i] = StarConjunction.Nearest(chart, longitudes[i], StarConjunction.DefaultOrb, out _chartOrb[i]);
            _natalBody[i] = StarConjunction.Nearest(natal, longitudes[i], StarConjunction.DefaultOrb, out _natalOrb[i]);
            _birthBody[i] = birth is not null && birth.Available[i]
                ? StarConjunction.Nearest(natal, birth.Longitudes[i], StarConjunction.DefaultOrb, out _birthOrb[i])
                : -1;
            bool conjunct = _chartBody[i] >= 0 || _natalBody[i] >= 0 || _birthBody[i] >= 0;
            if (conjunct) _conjunctionCount++;
            if (_textMatch is not null && !_textMatch[i]) continue;
            if (_conjunctionsOnly && !conjunct) continue;
            _rows[_rowCount++] = i;
        }

        UpdateScrollBar();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true } mouse)
        {
            switch (mouse.ButtonIndex)
            {
                case MouseButton.WheelUp:
                    ScrollTo(_first - 3);
                    AcceptEvent();
                    return;
                case MouseButton.WheelDown:
                    ScrollTo(_first + 3);
                    AcceptEvent();
                    return;
                case MouseButton.Left:
                    int row = (int)((mouse.Position.Y - Pad - 2 * _lineHeight) / _lineHeight);
                    int index = _first + row;
                    if (row >= 0 && index < _rowCount && mouse.Position.X < Size.X - 12) Choose(index);
                    AcceptEvent();
                    return;
            }
        }
        else if (@event is InputEventKey { Pressed: true } key && _rowCount > 0)
        {
            int delta = key.Keycode switch
            {
                Key.Up => -1,
                Key.Down => 1,
                Key.Pageup => -VisibleRows(),
                Key.Pagedown => VisibleRows(),
                _ => 0,
            };
            if (delta == 0) return;
            int current = SelectedRow();
            Choose(Math.Clamp((current < 0 ? _first : current) + delta, 0, _rowCount - 1));
            AcceptEvent();
        }
    }

    public override void _Draw()
    {
        DrawCount++;
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Panel);
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Border, false, 1);
        float x = Pad;
        float y = Pad;
        DrawSummary(x, y);
        y += _lineHeight;
        DrawHeaders(x, y);
        y += _lineHeight;
        FixedStarSky? sky = _sky;
        if (sky is null) return;

        int rows = VisibleRows();
        float width = Size.X - 2 * Pad - 12;
        for (int r = 0; r < rows && _first + r < _rowCount; r++)
        {
            int i = _rows[_first + r];
            float ry = y + r * _lineHeight;
            if (i == _selected)
            {
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.AccentDim);
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.Accent, false, 1);
            }
            else if (((_first + r) & 1) == 1)
            {
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.Surface);
            }

            DrawRow(sky, i, x, ry, i == _selected);
        }
    }

    /// <summary>Cuántas filas, cuántas en conjunción e instante de las posiciones (en ámbar si no es el mostrado).</summary>
    private void DrawSummary(float x, float y)
    {
        FixedStarSky? sky = _sky;
        if (sky is null)
        {
            Label(x, y, "Calculando posiciones con Swiss Ephemeris…", InstrumentTheme.TextDim);
            return;
        }

        Span<char> l = _line;
        int n = CharFormat.WriteInt(_rowCount, 1, l);
        n += CharFormat.Write(" de ", l[n..]);
        n += CharFormat.WriteInt(sky.ByLongitude.Length, 1, l[n..]);
        n += CharFormat.Write(" · ", l[n..]);
        n += CharFormat.WriteInt(_conjunctionCount, 1, l[n..]);
        n += CharFormat.Write(" en conjunción · posiciones al ", l[n..]);
        n += CharFormat.WriteDateTime(sky.JulianDayUt, l[n..]);
        n += CharFormat.Write(" UT", l[n..]);
        bool stale = !sky.JulianDayUt.Equals(_currentJd);
        Chars(x, y, l[..n], stale ? InstrumentTheme.Warm : InstrumentTheme.TextDim);
        if (stale) Label(x + _advance * (n + 2), y, "(se recalculan al parar)", InstrumentTheme.Warm);
    }

    private void DrawHeaders(float x, float y)
    {
        Color c = InstrumentTheme.TextFaint;
        int shift = Shift();
        Label(x, y, "Nombre", c);
        if (shift == 0) Label(x + _advance * ColDesignation, y, "Design.", c);
        Label(x + _advance * (ColMagnitude - shift), y, "Mag.", c);
        Label(x + _advance * (ColSign - shift), y, "Signo ° ' \"", c);
        Label(x + _advance * (ColLongitude - shift), y, "Long.360°", c);
        Label(x + _advance * (ColLatitude - shift), y, "Latitud", c);
        Label(x + _advance * (ColDeclination - shift), y, "Declin.", c);
        if (_natal is null)
        {
            Label(x + _advance * ColChart, y, "☌ carta", c);
            return;
        }

        Label(x + _advance * ColTransit, y, "☌ tráns", c);
        Label(x + _advance * ColNatalNow, y, "☌ n.hoy", c);
        Label(x + _advance * ColNatalBirth, y, "☌ n.nac", _birthSky is null ? InstrumentTheme.TextFaint : InstrumentTheme.Accent);
    }

    private void DrawRow(FixedStarSky sky, int i, float x, float y, bool selected)
    {
        FixedStarEntry e = sky.Catalog[i];
        Color text = selected ? InstrumentTheme.TextStrong : InstrumentTheme.Text;
        Label(x, y, _names[i], e.IsRoyal ? InstrumentTheme.Accent : text);
        int shift = Shift();
        if (shift == 0) Label(x + _advance * ColDesignation, y, _designations[i], InstrumentTheme.TextDim);

        Span<char> l = _line;
        int n;
        if (double.IsNaN(e.Magnitude))
        {
            Label(x + _advance * (ColMagnitude - shift + 2), y, "—", InstrumentTheme.TextFaint);
        }
        else
        {
            n = 0;
            if (e.Magnitude >= 0) l[n++] = ' ';
            n += CharFormat.WriteFixed(e.Magnitude, 2, 1, false, l[n..]);
            Chars(x + _advance * (ColMagnitude - shift), y, l[..n], InstrumentTheme.TextDim);
        }

        double longitude = sky.Longitudes[i];
        Dms dms = Dms.FromLongitude(longitude);
        Label(x + _advance * (ColSign - shift), y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim);
        n = dms.FormatInSign(l);
        Chars(x + _advance * (ColSign - shift + 2), y, l[..n], text);

        n = CharFormat.WriteFixed(longitude, 4, 3, false, l);
        l[n++] = '°';
        n = CharFormat.PadTo(l, n, ColLatitude - ColLongitude);
        n += Dms.FormatSigned(sky.Latitudes[i], l[n..]);
        n = CharFormat.PadTo(l, n, ColDeclination - ColLongitude);
        n += Dms.FormatSigned(sky.Declinations[i], l[n..]);
        Chars(x + _advance * (ColLongitude - shift), y, l[..n], text);

        if (_chartBody[i] >= 0 && _frame is not null)
            Conjunction(x + _advance * (_natal is null ? ColChart : ColTransit), y, _frame.Positions[_chartBody[i]].Body,
                _chartOrb[i], text);
        if (_natal is null) return;
        if (_natalBody[i] >= 0)
            Conjunction(x + _advance * ColNatalNow, y, _natal.Positions[_natalBody[i]].Body, _natalOrb[i], text);
        if (_birthBody[i] >= 0)
            Conjunction(x + _advance * ColNatalBirth, y, _natal.Positions[_birthBody[i]].Body, _birthOrb[i], text);
    }

    /// <summary>Glifo del cuerpo y orbe en minutos y segundos (orbe &lt; 1°): «☉ 12'34"».</summary>
    private void Conjunction(float x, float y, CelestialBody body, double orb, Color color)
    {
        Label(x, y, AstroText.BodyGlyph(body), InstrumentTheme.AspectColor(AspectType.Conjunction));
        long seconds = (long)Math.Round(orb * 3600, MidpointRounding.AwayFromZero);
        Span<char> l = _line;
        int n = CharFormat.WriteInt(seconds / 60, 2, l);
        l[n++] = '\'';
        n += CharFormat.WriteInt(seconds % 60, 2, l[n..]);
        l[n++] = '"';
        Chars(x + _advance * 2, y, l[..n], color);
    }

    /// <summary>Desplazamiento de las columnas en bi-rueda (sin designación).</summary>
    private int Shift() => _natal is null ? 0 : BiWheelShift;

    private int SelectedRow()
    {
        for (int r = 0; r < _rowCount; r++)
            if (_rows[r] == _selected) return r;
        return -1;
    }

    private void Choose(int row)
    {
        _selected = _rows[row];
        int rows = VisibleRows();
        if (row < _first || row >= _first + rows) ScrollTo(row - rows / 3);
        QueueRedraw();
        StarChosen?.Invoke(_selected);
    }

    private int VisibleRows() => Math.Max(1, (int)((Size.Y - 2 * Pad - 2 * _lineHeight) / _lineHeight));

    private void ScrollTo(int first)
    {
        _first = Math.Clamp(first, 0, Math.Max(0, _rowCount - VisibleRows()));
        _scroll.SetValueNoSignal(_first);
        QueueRedraw();
    }

    private void OnScrolled(double value)
    {
        _first = (int)value;
        QueueRedraw();
    }

    private void OnResized()
    {
        UpdateScrollBar();
        QueueRedraw();
    }

    /// <summary>Sin asignaciones (propiedades numéricas de la barra).</summary>
    private void UpdateScrollBar()
    {
        if (_scroll is null) return;
        int rows = VisibleRows();
        _first = Math.Clamp(_first, 0, Math.Max(0, _rowCount - rows));
        if (_scroll.MaxValue != _rowCount) _scroll.MaxValue = _rowCount;
        if (_scroll.Page != rows) _scroll.Page = rows;
        bool visible = _rowCount > rows;
        if (_scroll.Visible != visible) _scroll.Visible = visible;
        if ((int)_scroll.Value != _first) _scroll.SetValueNoSignal(_first);
    }

    private static string Fit(string text, int width) => text.Length <= width ? text : text[..(width - 1)] + "…";

    private void Label(float x, float y, string text, Color color) =>
        GlyphRun.Draw(_font, GetCanvasItem(), x, y + _ascent, text, _advance, FontSizeBase, color);

    private void Chars(float x, float y, ReadOnlySpan<char> text, Color color) =>
        GlyphRun.Draw(_font, GetCanvasItem(), x, y + _ascent, text, _advance, FontSizeBase, color);
}
