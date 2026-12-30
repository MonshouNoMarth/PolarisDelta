using System;
using System.Collections.Generic;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Cycles;

/// <summary>
/// Mapa de eventos: una fila por par (tránsito → referencia) y el tiempo en horizontal. Cada evento es un punto
/// del color de su aspecto; las pasadas de una misma serie (repetidas por retrogradación) quedan unidas por una
/// línea. Una línea vertical sigue al instante mostrado en la rueda.
/// </summary>
/// <remarks>
/// Las filas, las marcas de año y los enlaces entre pasadas se preparan en <see cref="SetResult"/> (acción del
/// usuario). <see cref="_Draw"/> solo recorre arrays preasignados (0 B por frame); los puntos que caerían en el mismo
/// píxel de una fila se dibujan una vez.
/// </remarks>
public partial class CycleMap2D : Control
{
    private const int FontSizeBase = 12;
    private const float LabelWidth = 62;
    private const float Top = 26;
    private const float Bottom = 22;
    private const float RightPad = 12;

    private Font _font = null!;
    private float _ascent;

    private CycleEvent[] _events = [];
    private int[] _rowOfEvent = [];
    private int[] _previousPass = [];
    private CelestialBody[] _rowTransit = [];
    private string[] _rowTargetGlyph = [];
    private bool[] _rowFixed = [];
    private int[] _lastPixel = [];
    private double[] _tickJd = [];
    private string[] _tickLabel = [];
    private double _start;
    private double _end = 1;
    private int _selected = -1;
    private double _cursorJd = double.NaN;

    /// <summary>El usuario pulsó sobre un evento (índice en los eventos).</summary>
    public event Action<int>? EventChosen;

    public int DrawCount { get; private set; }

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        _ascent = _font.GetAscent(FontSizeBase);
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        Resized += QueueRedraw;
    }

    /// <summary>Prepara filas y enlaces para un resultado. Asigna: llamar solo al recibir un resultado nuevo.</summary>
    public void SetResult(CycleSearchResult? result)
    {
        _selected = -1;
        if (result is null)
        {
            _events = [];
            _rowTransit = [];
            QueueRedraw();
            return;
        }

        CycleQuery q = result.Query;
        _events = result.Events;
        _start = q.StartJd;
        _end = q.EndJd;

        // Filas en el orden de la consulta (el de CycleSearch): cada tránsito sobre los cuerpos natales, los ángulos
        // natales y los comienzos de signo, y después los pares entre tránsitos.
        var transit = new List<CelestialBody>();
        var glyph = new List<string>();
        var isFixed = new List<bool>();
        var index = new Dictionary<(CelestialBody, int), int>();
        for (int a = 0; a < q.TransitBodies.Length; a++)
        {
            CelestialBody t = q.TransitBodies[a];
            foreach (CelestialBody n in q.NatalBodies) AddRow(t, CycleTargetKind.NatalBody, n, default, default);
            foreach (ChartAngle angle in q.NatalAngles) AddRow(t, CycleTargetKind.NatalAngle, default, angle, default);
            for (int i = 0; i < q.IngressCount; i++)
                AddRow(t, CycleTargetKind.SignIngress, default, default, CycleQuery.IngressSign(q.Ingresses, i));
            if (!q.IncludeTransitPairs) continue;
            for (int b = a + 1; b < q.TransitBodies.Length; b++)
                AddRow(t, CycleTargetKind.TransitBody, q.TransitBodies[b], default, default);
        }

        _rowTransit = transit.ToArray();
        _rowTargetGlyph = glyph.ToArray();
        _rowFixed = isFixed.ToArray();
        _lastPixel = new int[_rowTransit.Length];

        _rowOfEvent = new int[_events.Length];
        _previousPass = new int[_events.Length];
        var lastOfSeries = new Dictionary<(int Row, double Angle), int>();
        for (int i = 0; i < _events.Length; i++)
        {
            CycleEvent e = _events[i];
            int row = index[(e.Transit, e.TargetKey)];
            _rowOfEvent[i] = row;
            _previousPass[i] = e.Pass > 1 && lastOfSeries.TryGetValue((row, e.PhaseAngle), out int prev) ? prev : -1;
            lastOfSeries[(row, e.PhaseAngle)] = i;
        }

        BuildTicks();
        QueueRedraw();
        return;

        void AddRow(CelestialBody t, CycleTargetKind kind, CelestialBody body, ChartAngle angle, ZodiacSign sign)
        {
            int id = kind switch
            {
                CycleTargetKind.NatalAngle => (int)angle,
                CycleTargetKind.SignIngress => (int)sign,
                _ => (int)body,
            };
            index[(t, CycleEvent.TargetKeyOf(kind, id))] = transit.Count;
            transit.Add(t);
            glyph.Add(CycleText.TargetGlyph(kind, body, angle, sign));
            isFixed.Add(kind != CycleTargetKind.TransitBody);
        }
    }

    public void Select(int index)
    {
        _selected = index;
        QueueRedraw();
    }

    /// <summary>Instante mostrado en la rueda (línea vertical). Sin asignaciones.</summary>
    public void SetCursor(double jd)
    {
        if (jd == _cursorJd) return;
        _cursorJd = jd;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } mouse) return;
        int rows = _rowTransit.Length;
        if (rows == 0) return;
        float rowHeight = RowHeight();
        int row = (int)((mouse.Position.Y - Top) / rowHeight);
        if (row < 0 || row >= rows) return;

        int best = -1;
        float bestDistance = 8;
        for (int i = 0; i < _events.Length; i++)
        {
            if (_rowOfEvent[i] != row) continue;
            float d = Math.Abs(X(_events[i].JulianDayUt) - mouse.Position.X);
            if (d >= bestDistance) continue;
            bestDistance = d;
            best = i;
        }

        if (best < 0) return;
        Select(best);
        EventChosen?.Invoke(best);
        AcceptEvent();
    }

    public override void _Draw()
    {
        DrawCount++;
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Panel);
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Border, false, 1);
        Text(10, 6, "MAPA DE EVENTOS", InstrumentTheme.Accent);
        DrawLegend();
        int rows = _rowTransit.Length;
        if (rows == 0)
        {
            Text(10, Top + 6, "Sin resultados: elige cuerpos, aspectos y rango, y pulsa Buscar.", InstrumentTheme.TextFaint);
            return;
        }

        float left = LabelWidth;
        float right = Size.X - RightPad;
        float rowHeight = RowHeight();
        bool labels = rowHeight >= 11;

        for (int r = 0; r < rows; r++)
        {
            float y = Top + r * rowHeight;
            if ((r & 1) == 1) DrawRect(new Rect2(left, y, right - left, rowHeight), InstrumentTheme.Surface);
            if (r > 0 && _rowTransit[r] != _rowTransit[r - 1])
                DrawLine(new Vector2(6, y), new Vector2(right, y), InstrumentTheme.Grid, 1);
            if (labels)
            {
                float ty = y + (rowHeight - FontSizeBase) * 0.5f - 1;
                Text(8, ty, AstroText.BodyGlyph(_rowTransit[r]), InstrumentTheme.Accent);
                Text(24, ty, "→", InstrumentTheme.TextFaint);
                Text(40, ty, _rowTargetGlyph[r], _rowFixed[r] ? InstrumentTheme.Text : InstrumentTheme.Accent);
            }
            else if (r == 0 || _rowTransit[r] != _rowTransit[r - 1])
            {
                // Filas demasiado bajas para rotular cada par: un rótulo por grupo de tránsito, centrado.
                int end = r + 1;
                while (end < rows && _rowTransit[end] == _rowTransit[r]) end++;
                float ty = y + ((end - r) * rowHeight - FontSizeBase) * 0.5f - 1;
                Text(8, ty, AstroText.BodyGlyph(_rowTransit[r]), InstrumentTheme.Accent);
            }

            _lastPixel[r] = int.MinValue;
        }

        float bottom = Top + rows * rowHeight;
        for (int k = 0; k < _tickJd.Length; k++)
        {
            float x = X(_tickJd[k]);
            DrawLine(new Vector2(x, Top), new Vector2(x, bottom + 4), InstrumentTheme.Border, 1);
            Text(x - _tickLabel[k].Length * 3.6f, bottom + 6, _tickLabel[k], InstrumentTheme.TextDim);
        }

        // Enlaces entre pasadas de una serie.
        for (int i = 0; i < _events.Length; i++)
        {
            int prev = _previousPass[i];
            if (prev < 0) continue;
            float y = Top + (_rowOfEvent[i] + 0.5f) * rowHeight;
            Color c = InstrumentTheme.AspectDistinct(_events[i].Aspect);
            c.A = 0.6f;
            DrawLine(new Vector2(X(_events[prev].JulianDayUt), y), new Vector2(X(_events[i].JulianDayUt), y), c, 2);
        }

        float radius = Math.Clamp(rowHeight * 0.32f, 1.5f, 4f);
        for (int i = 0; i < _events.Length; i++)
        {
            int row = _rowOfEvent[i];
            float x = X(_events[i].JulianDayUt);
            int pixel = (int)x;
            if (pixel == _lastPixel[row] && i != _selected) continue;
            _lastPixel[row] = pixel;
            float y = Top + (row + 0.5f) * rowHeight;
            Color color = InstrumentTheme.AspectDistinct(_events[i].Aspect);
            // Estación sin cruce: anillo hueco (el aspecto no llega a ser exacto).
            if (_events[i].IsStation) DrawArc(new Vector2(x, y), radius, 0, MathF.Tau, 12, color, 1.2f, true);
            else DrawCircle(new Vector2(x, y), radius, color);
        }

        if (_selected >= 0 && _selected < _events.Length)
        {
            float x = X(_events[_selected].JulianDayUt);
            float y = Top + (_rowOfEvent[_selected] + 0.5f) * rowHeight;
            DrawLine(new Vector2(x, Top), new Vector2(x, bottom), InstrumentTheme.Warm, 1);
            DrawCircle(new Vector2(x, y), radius + 2, InstrumentTheme.Warm);
        }

        if (!double.IsNaN(_cursorJd) && _cursorJd >= _start && _cursorJd <= _end)
        {
            float x = X(_cursorJd);
            DrawDashedLine(new Vector2(x, Top), new Vector2(x, bottom), InstrumentTheme.Accent, 1, 4);
        }
    }

    private void DrawLegend()
    {
        float x = Size.X - 5 * 112 - 84 - RightPad;
        for (int i = 0; i < 5; i++)
        {
            var type = (AspectType)i;
            DrawCircle(new Vector2(x + 4, 13), 4, InstrumentTheme.AspectDistinct(type));
            Text(x + 12, 6, AstroText.AspectGlyph(type), InstrumentTheme.TextDim);
            Text(x + 26, 6, AstroText.Aspect(type), InstrumentTheme.TextFaint);
            x += 112;
        }

        DrawArc(new Vector2(x + 4, 13), 4, 0, MathF.Tau, 12, InstrumentTheme.TextDim, 1.2f, true);
        Text(x + 12, 6, "Estación", InstrumentTheme.TextFaint);
    }

    private void BuildTicks()
    {
        JulianDate.FromJulianDay(_start, out int y0, out _, out _, out _, out _, out _);
        JulianDate.FromJulianDay(_end, out int y1, out _, out _, out _, out _, out _);
        int span = Math.Max(1, y1 - y0);
        int step = span <= 12 ? 1 : span <= 30 ? 2 : span <= 60 ? 5 : span <= 120 ? 10 : 20;
        var jd = new List<double>();
        var label = new List<string>();
        for (int y = (y0 / step + 1) * step; y <= y1; y += step)
        {
            jd.Add(JulianDate.ToJulianDay(y, 1, 1, 0));
            label.Add(y.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        _tickJd = jd.ToArray();
        _tickLabel = label.ToArray();
    }

    private float RowHeight() => _rowTransit.Length == 0 ? 0 : (Size.Y - Top - Bottom) / _rowTransit.Length;

    private float X(double jd) =>
        LabelWidth + (float)((jd - _start) / (_end - _start)) * (Size.X - RightPad - LabelWidth);

    private void Text(float x, float y, string text, Color color) =>
        DrawString(_font, new Vector2(x, y + _ascent), text, HorizontalAlignment.Left, -1, FontSizeBase, color);
}
