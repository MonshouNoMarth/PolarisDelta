using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Eclipses;

/// <summary>
/// Tabla de eclipses dibujada en <see cref="_Draw"/> (rejilla monoespaciada, celdas no nodo): máximo (UT), tipo,
/// magnitud (penumbral en los penumbrales), Saros, Sol y Luna en el zodiaco elegido, latitud de la Luna y lugar del
/// máximo (solares). Solo se
/// formatean las filas visibles.
/// </summary>
/// <remarks>
/// Zero-GC: texto variable en un <c>char[]</c> reutilizado y dibujado carácter a carácter con
/// <see cref="TextCache"/>; el resto son cadenas estáticas. Rueda del ratón, teclado y barra lateral para
/// desplazarse; clic para elegir un eclipse.
/// </remarks>
public partial class EclipseTable2D : Control
{
    private const int FontSizeBase = 13;
    private const float Pad = 10;

    // Columnas (en caracteres).
    private const int ColType = 21;
    private const int ColMagnitude = 33;
    private const int ColSaros = 41;
    private const int ColSun = 49;
    private const int ColMoon = 62;
    private const int ColBeta = 75;
    private const int ColPlace = 82;

    private readonly char[] _line = new char[64];
    private Font _font = null!;
    private float _advance;
    private float _lineHeight;
    private float _ascent;
    private VScrollBar _scroll = null!;

    private Eclipse[] _events = [];
    private int _first;
    private int _selected = -1;
    private int _current = -1;

    /// <summary>El usuario eligió una fila (índice en los eclipses).</summary>
    public event Action<int>? RowChosen;

    public int DrawCount { get; private set; }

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

    public void SetEclipses(Eclipse[] eclipses)
    {
        _events = eclipses;
        _first = 0;
        _selected = -1;
        _current = -1;
        UpdateScrollBar();
        QueueRedraw();
    }

    /// <summary>Marca la fila elegida y la hace visible.</summary>
    public void Select(int index)
    {
        _selected = index;
        if (index >= 0 && (index < _first || index >= _first + VisibleRows()))
            ScrollTo(index - VisibleRows() / 3);
        QueueRedraw();
    }

    /// <summary>Primer eclipse posterior al instante mostrado (se marca en el margen). Sin asignaciones.</summary>
    public void SetCurrent(int index)
    {
        if (index == _current) return;
        _current = index;
        QueueRedraw();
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
                    int row = (int)((mouse.Position.Y - Pad - _lineHeight) / _lineHeight);
                    int index = _first + row;
                    if (row >= 0 && index < _events.Length && mouse.Position.X < Size.X - 12) Choose(index);
                    AcceptEvent();
                    return;
            }
        }
        else if (@event is InputEventKey { Pressed: true } key && _events.Length > 0)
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
            Choose(Math.Clamp((_selected < 0 ? _first : _selected) + delta, 0, _events.Length - 1));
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
        DrawHeaders(x, y);
        y += _lineHeight;
        if (_events.Length == 0) return;

        int rows = VisibleRows();
        float width = Size.X - 2 * Pad - 12;
        for (int r = 0; r < rows && _first + r < _events.Length; r++)
        {
            int i = _first + r;
            float ry = y + r * _lineHeight;
            if (i == _selected)
            {
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.AccentDim);
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.Accent, false, 1);
            }
            else if ((i & 1) == 1)
            {
                DrawRect(new Rect2(x - 4, ry - 1, width + 8, _lineHeight), InstrumentTheme.Surface);
            }

            if (i == _current)
                DrawRect(new Rect2(x - 8, ry, 3, _lineHeight - 2), InstrumentTheme.Warm);
            DrawRow(_events[i], x, ry, i == _selected);
        }
    }

    private void DrawHeaders(float x, float y)
    {
        Color c = InstrumentTheme.TextFaint;
        Label(x, y, "Máximo / hora UT", c);
        Label(x + _advance * ColType, y, "Tipo", c);
        Label(x + _advance * ColMagnitude, y, "Magn.", c);
        Label(x + _advance * ColSaros, y, "Saros", c);
        Label(x + _advance * ColSun, y, "Sol", c);
        Label(x + _advance * ColMoon, y, "Luna", c);
        Label(x + _advance * ColBeta, y, "β Luna", c);
        if (ShowPlace()) Label(x + _advance * ColPlace, y, "Máximo en", c);
    }

    private void DrawRow(in Eclipse e, float x, float y, bool selected)
    {
        Span<char> l = _line;
        Color text = selected ? InstrumentTheme.TextStrong : InstrumentTheme.Text;
        int n = CharFormat.WriteDateTime(e.MaximumJd, l);
        Chars(x, y, l[..n], text);

        bool solar = e.Kind == EclipseKind.Solar;
        Label(x + _advance * ColType, y, solar ? "☉" : "☽", solar ? InstrumentTheme.Warm : InstrumentTheme.Accent);
        Label(x + _advance * (ColType + 2), y, EclipseText.Type(e.Type), TypeColor(e.Type));

        // Penumbral: la magnitud umbral es negativa; se muestra la penumbral.
        bool penumbral = e.Type == EclipseType.Penumbral;
        n = CharFormat.WriteFixed(penumbral ? e.PenumbralMagnitude : e.Magnitude, 4, 1, false, l);
        Chars(x + _advance * ColMagnitude, y, l[..n], penumbral ? InstrumentTheme.TextDim : text);

        n = CharFormat.WriteInt(e.SarosSeries, 3, l);
        l[n++] = '/';
        n += CharFormat.WriteInt(e.SarosMember, 1, l[n..]);
        Chars(x + _advance * ColSaros, y, l[..n], InstrumentTheme.TextDim);

        Zodiacal(x + _advance * ColSun, y, e.SunLongitude, text);
        Zodiacal(x + _advance * ColMoon, y, e.MoonLongitude, text);

        n = CharFormat.WriteFixed(e.MoonLatitude, 2, 1, true, l);
        l[n++] = '°';
        Chars(x + _advance * ColBeta, y, l[..n], InstrumentTheme.TextDim);

        if (!ShowPlace()) return;
        if (!solar)
        {
            Label(x + _advance * ColPlace, y, "—", InstrumentTheme.TextFaint);
            return;
        }

        n = EclipseText.WritePlace(e.MaximumLatitude, e.MaximumLongitude, l);
        Chars(x + _advance * ColPlace, y, l[..n], e.IsCentral ? text : InstrumentTheme.TextDim);
    }

    private static Color TypeColor(EclipseType type) => type switch
    {
        EclipseType.Total or EclipseType.Hybrid => InstrumentTheme.TextStrong,
        EclipseType.Annular => InstrumentTheme.Text,
        _ => InstrumentTheme.TextDim,
    };

    private void Zodiacal(float x, float y, double longitude, Color color)
    {
        Dms dms = Dms.FromLongitude(longitude);
        Label(x, y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim);
        Span<char> l = _line;
        int n = dms.FormatInSign(l);
        Chars(x + _advance * 2, y, l[..n], color);
    }

    private void Choose(int index)
    {
        Select(index);
        RowChosen?.Invoke(index);
    }

    /// <summary>La columna del lugar del máximo solo se dibuja si cabe entera.</summary>
    private bool ShowPlace() => Pad + _advance * (ColPlace + 12) <= Size.X - 14;

    private int VisibleRows() => Math.Max(1, (int)((Size.Y - 2 * Pad - _lineHeight) / _lineHeight));

    private void ScrollTo(int first)
    {
        _first = Math.Clamp(first, 0, Math.Max(0, _events.Length - VisibleRows()));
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

    private void UpdateScrollBar()
    {
        if (_scroll is null) return;
        int rows = VisibleRows();
        _scroll.MaxValue = _events.Length;
        _scroll.Page = rows;
        _scroll.Visible = _events.Length > rows;
        _first = Math.Clamp(_first, 0, Math.Max(0, _events.Length - rows));
        _scroll.SetValueNoSignal(_first);
    }

    private void Label(float x, float y, string text, Color color) =>
        GlyphRun.Draw(_font, GetCanvasItem(), x, y + _ascent, text, _advance, FontSizeBase, color);

    private void Chars(float x, float y, ReadOnlySpan<char> text, Color color) =>
        GlyphRun.Draw(_font, GetCanvasItem(), x, y + _ascent, text, _advance, FontSizeBase, color);
}
