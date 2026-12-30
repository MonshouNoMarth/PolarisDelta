using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Cycles;

/// <summary>
/// Tabla de eventos de ciclo dibujada en <see cref="_Draw"/> (rejilla monoespaciada, celdas no nodo): fecha UT,
/// par y aspecto con su ángulo de fase, fase creciente/menguante, pasada de la serie, posiciones, D/Rx, velocidad
/// de la fase y día juliano. Solo se formatean las filas visibles.
/// </summary>
/// <remarks>
/// Zero-GC: texto variable en un <c>char[]</c> reutilizado y dibujado carácter a carácter con
/// <see cref="TextCache"/>; el resto son cadenas estáticas. Rueda del ratón y barra lateral para desplazarse; clic
/// para elegir un evento.
/// </remarks>
public partial class CycleTable2D : Control
{
    private const int FontSizeBase = 13;
    private const float Pad = 10;

    // Columnas (en caracteres).
    private const int ColTransit = 21;
    private const int ColAspect = 28;
    private const int ColTarget = 35;
    private const int ColPhase = 43;
    private const int ColPass = 49;
    private const int ColTransitPos = 54;
    private const int ColTransitMov = 67;
    private const int ColTargetPos = 70;
    private const int ColSpeed = 83;
    private const int ColJd = 92;

    private readonly char[] _line = new char[64];
    private Font _font = null!;
    private float _advance;
    private float _lineHeight;
    private float _ascent;
    private VScrollBar _scroll = null!;

    private CycleEvent[] _events = [];
    private int _first;
    private int _selected = -1;
    private int _current = -1;

    /// <summary>El usuario eligió una fila (índice en los eventos).</summary>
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

    public void SetEvents(CycleEvent[] events)
    {
        _events = events;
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

    /// <summary>Primer evento posterior al instante mostrado (se marca en el margen). Sin asignaciones.</summary>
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
        Label(x, y, "Fecha / hora UT", c);
        Label(x + _advance * ColTransit, y, "Tráns.", c);
        Label(x + _advance * ColAspect, y, "Asp.", c);
        Label(x + _advance * ColTarget, y, "Ref.", c);
        Label(x + _advance * ColPhase, y, "Fase", c);
        Label(x + _advance * ColPass, y, "Pas.", c);
        Label(x + _advance * ColTransitPos, y, "Tránsito", c);
        Label(x + _advance * ColTransitMov, y, "Mv", c);
        Label(x + _advance * ColTargetPos, y, "Referencia", c);
        Label(x + _advance * ColSpeed, y, "Vel.°/d", c);
        if (ShowJd()) Label(x + _advance * ColJd, y, "JD (UT)", c);
    }

    private void DrawRow(in CycleEvent e, float x, float y, bool selected)
    {
        Span<char> l = _line;
        Color text = selected ? InstrumentTheme.TextStrong : InstrumentTheme.Text;
        int n = CharFormat.WriteDateTime(e.JulianDayUt, l);
        Chars(x, y, l[..n], text);

        Label(x + _advance * ColTransit, y, AstroText.BodyGlyph(e.Transit), InstrumentTheme.Accent);
        Label(x + _advance * (ColTransit + 2), y, CycleText.Short(e.Transit), InstrumentTheme.TextDim);

        Label(x + _advance * ColAspect, y, AstroText.AspectGlyph(e.Aspect), InstrumentTheme.AspectDistinct(e.Aspect));
        n = CharFormat.WriteInt((long)Math.Round(e.PhaseAngle), 3, l);
        l[n++] = '°';
        Chars(x + _advance * (ColAspect + 2), y, l[..n], InstrumentTheme.TextDim);

        // Referencia fija (natal o comienzo de signo) en color de texto; otro tránsito en color de acento.
        Color targetColor = e.TargetIsFixed ? InstrumentTheme.Text : InstrumentTheme.Accent;
        Label(x + _advance * ColTarget, y, CycleText.TargetGlyph(e.TargetKind, e.Target, e.TargetAngle, e.TargetSign),
            targetColor);
        Label(x + _advance * (ColTarget + 2), y, CycleText.TargetShort(e.TargetKind, e.Target, e.TargetAngle,
            e.TargetSign), InstrumentTheme.TextDim);
        if (e.TargetIsNatal) Label(x + _advance * (ColTarget + 6), y, "n", InstrumentTheme.TextFaint);

        Label(x + _advance * ColPhase, y, e.IsWaxing ? "crec." : e.IsWaning ? "meng." : "—", InstrumentTheme.TextDim);
        if (e.IsStation) Label(x + _advance * ColPass, y, "est.", InstrumentTheme.Warm);
        else
            Label(x + _advance * ColPass, y, CycleText.Pass(e.Pass, e.PassCount),
                e.PassCount > 1 ? InstrumentTheme.Warm : InstrumentTheme.TextFaint);

        Zodiacal(x + _advance * ColTransitPos, y, e.TransitLongitude, text);
        bool rx = e.TransitSpeed < 0;
        Label(x + _advance * ColTransitMov, y, rx ? "Rx" : "D", rx ? InstrumentTheme.Warm : InstrumentTheme.Text);
        Zodiacal(x + _advance * ColTargetPos, y, e.TargetLongitude, text);

        if (e.IsStation)
        {
            // En una estación la velocidad es 0: se muestra, en otro color, lo que faltó para el aspecto (fase − θ).
            n = CharFormat.WriteFixed(e.Offset, 2, 1, true, l);
            l[n++] = '°';
            Chars(x + _advance * ColSpeed, y, l[..n], InstrumentTheme.Warm);
        }
        else
        {
            n = CharFormat.WriteFixed(e.RelativeSpeed, 4, 1, true, l);
            Chars(x + _advance * ColSpeed, y, l[..n], text);
        }
        if (!ShowJd()) return;
        n = CharFormat.WriteFixed(e.JulianDayUt, 4, 1, false, l);
        Chars(x + _advance * ColJd, y, l[..n], InstrumentTheme.TextDim);
    }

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

    /// <summary>La columna del día juliano solo se dibuja si cabe entera.</summary>
    private bool ShowJd() => Pad + _advance * (ColJd + 12) <= Size.X - 14;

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
