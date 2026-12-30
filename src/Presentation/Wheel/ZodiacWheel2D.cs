using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Layout;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Selection;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Wheel;

/// <summary>
/// Rueda zodiacal vectorial dibujada en <see cref="_Draw"/>: anillo de signos graduado, casas y ejes, planetas
/// con anti-solapamiento de glifos (la Parte de la Fortuna, ⊗, entra en el reparto si la carta tiene casas propias) y
/// cuerdas de aspectos con grosor proporcional a la exactitud. Con
/// <see cref="Outer"/> se dibuja como bi-rueda (natal dentro, tránsitos fuera).
/// </summary>
/// <remarks>
/// Zero-GC: todo se calcula en <c>double</c> sobre buffers preasignados en <see cref="_Ready"/> y se convierte a
/// <c>float</c> solo al emitir la primitiva. Los textos variables salen de <see cref="TextCache"/>.
/// Orientación: el Ascendente (o 0° Aries si la carta no tiene casas) a la izquierda; longitudes crecientes en
/// sentido antihorario.
/// <para>Dos capas: el fondo (<see cref="WheelBackdrop2D"/>: anillos, graduación, casas y ejes) solo se redibuja
/// cuando cambia su geometría; este control dibuja encima lo que se mueve con el tiempo (aspectos y cuerpos).</para>
/// <para>Interacción: el cuerpo bajo el puntero se resalta junto con sus aspectos (y su fila en la tabla, a través de
/// <see cref="Selection"/>); un clic lo fija y otro en vacío lo suelta; la rueda del ratón mueve el tiempo
/// (<see cref="TimeStepRequested"/>).</para>
/// </remarks>
public partial class ZodiacWheel2D : Control
{
    private const int MaxBodies = ChartFrame.MaxBodies;
    private const double Deg = Math.PI / 180.0;

    private const string FortuneGlyph = "⊗";

    /// <summary>Opacidad relativa de los aspectos que no tocan al cuerpo resaltado.</summary>
    private const float DimmedAspect = 0.16f;

    // Un hueco más para la Parte de la Fortuna (cartas con casas propias) y dos para los ángulos progresados.
    private const int ExtraPoints = 3;
    private readonly double[] _angles = new double[MaxBodies + ExtraPoints];
    private readonly double[] _spread = new double[MaxBodies + ExtraPoints];
    private readonly int[] _order = new int[MaxBodies + ExtraPoints];
    private readonly string[] _bodyGlyphs = new string[(int)CelestialBody.Eris + 1];

    private Font _font = null!;
    private WheelBackdrop2D _backdrop = null!;
    private WheelGeometry _g;
    private Rid _canvas;
    private ChartSelection? _selection;

    /// <summary>Carta principal (o natal en bi-rueda).</summary>
    public ChartFrame? Inner { get; set; }

    /// <summary>Tránsitos para la bi-rueda; null = rueda simple.</summary>
    public ChartFrame? Outer { get; set; }

    public bool ShowAspects { get; set; } = true;

    /// <summary>Cuerpo señalado y fijado, compartido con la tabla. Asignar una vez (en <c>_Ready</c> del propietario).</summary>
    public ChartSelection? Selection
    {
        get => _selection;
        set
        {
            if (_selection is not null) _selection.Changed -= QueueRedraw;
            _selection = value;
            if (_selection is not null) _selection.Changed += QueueRedraw;
        }
    }

    /// <summary>
    /// Rueda del ratón sobre la carta: paso de tiempo pedido en días (arriba = adelante; 1 h, con Mayús 1 día y con
    /// Ctrl 1 minuto).
    /// </summary>
    public event Action<double>? TimeStepRequested;

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        for (int i = 0; i < _bodyGlyphs.Length; i++)
            _bodyGlyphs[i] = AstroText.BodyGlyph((CelestialBody)i);
        _backdrop = new WheelBackdrop2D { Name = "Backdrop" };
        AddChild(_backdrop);
        Resized += QueueRedraw;
        MouseExited += OnMouseExited;
    }

    public override void _ExitTree() => Selection = null;

    /// <summary>Número de veces que se ha dibujado la capa de cuerpos y aspectos (verificación por línea de comandos).</summary>
    public int DrawCount { get; private set; }

    /// <summary>Número de veces que se ha dibujado el fondo.</summary>
    public int BackdropDrawCount => _backdrop.DrawCount;

    /// <summary>Tiempo de dibujo acumulado de las dos capas (µs) y dibujos de la capa de cuerpos.</summary>
    public double DrawMicroseconds => _timer.TotalMicroseconds + _backdrop.Timer.TotalMicroseconds;

    private DrawTimer _timer;

    /// <summary>
    /// Pide redibujar la carta: siempre cuerpos y aspectos; el fondo solo si cambió su geometría. Sin asignaciones.
    /// </summary>
    public void Refresh()
    {
        _backdrop.Sync(Inner, Outer is not null);
        QueueRedraw();
    }

    /// <summary>Redibuja las dos capas (cambio de tema).</summary>
    public void RefreshAll()
    {
        _backdrop.Sync(Inner, Outer is not null);
        _backdrop.QueueRedraw();
        QueueRedraw();
    }

    // ───────────────────────── Puntero ─────────────────────────

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _selection?.SetHovered(BodyAt(motion.Position));
        }
        else if (@event is InputEventMouseButton { Pressed: true } button)
        {
            switch (button.ButtonIndex)
            {
                case MouseButton.Left:
                    // Suelta el foco de un campo de texto para que los atajos de teclado vuelvan a la carta.
                    GetViewport().GuiReleaseFocus();
                    _selection?.TogglePinned(BodyAt(button.Position));
                    AcceptEvent();
                    break;
                case MouseButton.WheelUp:
                    TimeStepRequested?.Invoke(WheelStep(button));
                    AcceptEvent();
                    break;
                case MouseButton.WheelDown:
                    TimeStepRequested?.Invoke(-WheelStep(button));
                    AcceptEvent();
                    break;
            }
        }
    }

    private static double WheelStep(InputEventMouseButton button) =>
        button.CtrlPressed ? 1.0 / 1440 : button.ShiftPressed ? 1.0 : 1.0 / 24;

    private void OnMouseExited() => _selection?.SetHovered(null);

    private BodyRef? BodyAt(Vector2 position) =>
        TryHit(position, out ChartFrame? chart, out bool fixedRing, out int index, out int n, out _, out _) && index < n
            ? new BodyRef(chart!.Positions[index].Body, fixedRing)
            : null;

    /// <summary>Nombre y posición eclíptica del cuerpo situado bajo el cursor.</summary>
    public override string _GetTooltip(Vector2 atPosition)
    {
        if (!TryHit(atPosition, out ChartFrame? chart, out _, out int index, out int n, out double fortune, out bool isDay))
            return string.Empty;

        if (index >= n && chart!.HasProgressedAngles && index >= AngleIndex(chart, n))
        {
            bool ascendant = index == AngleIndex(chart, n);
            return (ascendant ? "Ascendente progresado: " : "Medio cielo progresado: ") +
                   AstroText.ZodiacalShort(ascendant ? chart.ProgressedAscendant : chart.ProgressedMidheaven) +
                   " · por arco solar";
        }

        if (index == n)
            return "Parte de la Fortuna: " + AstroText.ZodiacalShort(fortune) +
                   (isDay ? " · carta diurna" : " · carta nocturna");

        // Mismo redondeo (Dms, al segundo) que las etiquetas de la rueda y la tabla de posiciones.
        BodyPosition body = chart!.Positions[index];
        string solar = chart.TryGet(CelestialBody.Sun, out BodyPosition sun)
            ? AstroText.SolarProximity(Dignities.SolarProximityOf(body, sun.Longitude))
            : string.Empty;
        return AstroText.Body(body.Body) + ": " + AstroText.ZodiacalShort(body.Longitude) +
               (body.IsRetrograde ? " · Retrógrado" : string.Empty) +
               (solar.Length > 0 ? " · " + solar : string.Empty);
    }

    /// <summary>
    /// Glifo bajo el cursor: carta a la que pertenece, si es la fija de una bi-rueda y su índice (<paramref name="n"/>
    /// = la Parte de la Fortuna). Repite el reparto anti-solapamiento del dibujo. Sin asignaciones.
    /// </summary>
    private bool TryHit(Vector2 cursor, out ChartFrame? chart, out bool fixedRing, out int index, out int n,
        out double fortune, out bool isDay)
    {
        chart = null;
        fixedRing = false;
        index = -1;
        n = 0;
        fortune = 0;
        isDay = false;
        ChartFrame? inner = Inner;
        if (inner is null) return false;
        _g = new WheelGeometry(Size, inner.HasHouses ? inner.Houses.Ascendant : 0.0);
        if (!_g.IsDrawable) return false;

        ChartFrame? outer = Outer;
        var rings = new WheelRings(_g.Radius, outer is not null, inner.HasHouses);
        if (outer is not null)
        {
            if (HitRing(outer, rings.Signs, rings.Split, cursor, out index, out n, out fortune, out isDay))
            {
                chart = outer;
                return true;
            }

            fixedRing = true;
            chart = inner;
            return HitRing(inner, rings.Split, rings.PlanetsInner, cursor, out index, out n, out fortune, out isDay);
        }

        chart = inner;
        return HitRing(inner, rings.Signs, rings.PlanetsInner, cursor, out index, out n, out fortune, out isDay);
    }

    private bool HitRing(ChartFrame chart, double outerEdge, double innerEdge, Vector2 cursor, out int index, out int n,
        out double fortune, out bool isDay)
    {
        index = -1;
        n = FillAngles(chart, out int count, out fortune, out isDay);
        if (count == 0) return false;

        double band = outerEdge - innerEdge;
        double glyphRadius = outerEdge - band * 0.36;
        int glyphSize = _g.FontSize(Outer is null ? 0.055 : 0.046);
        double minGap = glyphSize * 1.05 / glyphRadius / Deg;
        AngularSpread.Spread(_angles.AsSpan(0, count), minGap, _spread, _order);

        double hitRadius = Math.Max(8, glyphSize * 0.72);
        double hitRadiusSquared = hitRadius * hitRadius;
        for (int i = 0; i < count; i++)
        {
            Vector2 point = _g.Point(_spread[i], glyphRadius);
            double dx = cursor.X - point.X;
            double dy = cursor.Y - point.Y;
            if (dx * dx + dy * dy > hitRadiusSquared) continue;
            index = i;
            return true;
        }

        return false;
    }

    // ───────────────────────── Dibujo ─────────────────────────

    public override void _Draw()
    {
        _timer.Begin();
        DrawCount++;
        _canvas = GetCanvasItem();
        ChartFrame? inner = Inner;
        if (inner is not null)
        {
            _g = new WheelGeometry(Size, inner.HasHouses ? inner.Houses.Ascendant : 0.0);
            if (_g.IsDrawable) DrawChart(inner, Outer);
        }

        _timer.End();
    }

    private void DrawChart(ChartFrame inner, ChartFrame? outer)
    {
        bool biWheel = outer is not null;
        var rings = new WheelRings(_g.Radius, biWheel, inner.HasHouses);
        if (ShowAspects) DrawAspects(inner, outer, rings.Aspects);

        if (biWheel)
        {
            DrawBodies(outer!, rings.Signs, rings.Split, InstrumentTheme.Accent, fixedRing: false);
            DrawBodies(inner, rings.Split, rings.PlanetsInner, InstrumentTheme.Text, fixedRing: true);
        }
        else
        {
            DrawBodies(inner, rings.Signs, rings.PlanetsInner, InstrumentTheme.Text, fixedRing: false);
        }
    }

    private void DrawBodies(ChartFrame chart, double outerEdge, double innerEdge, Color color, bool fixedRing)
    {
        int n = FillAngles(chart, out int count, out double fortune, out _);
        if (count == 0) return;
        ReadOnlySpan<BodyPosition> positions = chart.Positions;

        double band = outerEdge - innerEdge;
        double glyphRadius = outerEdge - band * 0.36;
        double degreeRadius = outerEdge - band * 0.70;
        int glyphSize = _g.FontSize(Outer is null ? 0.055 : 0.046);
        int smallSize = _g.FontSize(Outer is null ? 0.024 : 0.021);
        double minGap = glyphSize * 1.05 / glyphRadius / Deg;
        // Desplazamiento vertical del centro a la línea base: una vez por tamaño, no por texto.
        float glyphMid = (_font.GetAscent(glyphSize) - _font.GetDescent(glyphSize)) / 2;
        float smallMid = (_font.GetAscent(smallSize) - _font.GetDescent(smallSize)) / 2;

        AngularSpread.Spread(_angles.AsSpan(0, count), minGap, _spread, _order);

        BodyRef? active = _selection?.Active;
        BodyRef? pinned = _selection?.Pinned;
        double tickLength = _g.Radius * 0.03;
        // Ángulos progresados (ASC y MC, tras los cuerpos y la Fortuna): rótulo de dos letras en lugar de glifo.
        int angleIndex = chart.HasProgressedAngles ? AngleIndex(chart, n) : int.MaxValue;
        int angleSize = _g.FontSize(Outer is null ? 0.034 : 0.029);
        float angleMid = (_font.GetAscent(angleSize) - _font.GetDescent(angleSize)) / 2;
        for (int i = 0; i < count; i++)
        {
            // La Fortuna (índice n) se dibuja como un cuerpo más, atenuada y sin movimiento propio.
            BodyPosition p = i < n ? positions[i] : default;
            bool isAngle = i >= angleIndex;
            double longitude = i < n ? p.Longitude
                : !isAngle ? fortune
                : i == angleIndex ? chart.ProgressedAscendant : chart.ProgressedMidheaven;
            bool isActive = i < n && active is { } a && a.Fixed == fixedRing && a.Body == p.Body;
            bool isPinned = i < n && pinned is { } pin && pin.Fixed == fixedRing && pin.Body == p.Body;
            Color tint = isAngle ? color : i == n ? InstrumentTheme.TextDim : p.IsRetrograde ? InstrumentTheme.Warm : color;

            // Marca en la posición real y guía hasta el glifo desplazado.
            Vector2 tickStart = _g.Point(longitude, outerEdge);
            Vector2 tickEnd = _g.Point(longitude, outerEdge - tickLength);
            DrawLine(tickStart, tickEnd, tint, isActive ? 3 : 2, true);
            Vector2 glyphAt = _g.Point(_spread[i], glyphRadius);
            Vector2 leaderEnd = _g.Point(_spread[i], glyphRadius + glyphSize * 0.62);
            DrawLine(tickEnd, leaderEnd, isActive ? tint : InstrumentTheme.TextFaint, 1, true);

            if (isActive)
                DrawCircle(glyphAt, glyphSize * 0.74f, InstrumentTheme.AccentDim, true, -1, true);
            if (isPinned)
                DrawArc(glyphAt, glyphSize * 0.74f, 0, Mathf.Tau, 32, InstrumentTheme.Accent, 1.5f, true);

            if (isAngle)
                DrawCentered(i == angleIndex ? "AC" : "MC", glyphAt, angleSize, angleMid, tint);
            else
                DrawCentered(i == n ? FortuneGlyph : _bodyGlyphs[(int)p.Body], glyphAt, glyphSize, glyphMid,
                    isActive ? InstrumentTheme.TextStrong : tint);

            // Grados y minutos dentro del signo (redondeo al minuto con acarreo coherente con Dms).
            Dms dms = Dms.FromLongitude(longitude);
            Vector2 labelAt = _g.Point(_spread[i], degreeRadius);
            DrawCentered(TextCache.Degrees[dms.Degrees], labelAt, smallSize, smallMid,
                isActive ? InstrumentTheme.Text : InstrumentTheme.TextDim);
            DrawCentered(TextCache.Minutes[dms.Minutes], labelAt + new Vector2(0, smallSize), smallSize, smallMid,
                InstrumentTheme.TextFaint);
            if (i < n && p.IsRetrograde)
                DrawCentered("℞", labelAt + new Vector2(0, -smallSize), smallSize, smallMid, InstrumentTheme.Warm);
        }
    }

    /// <summary>
    /// Longitudes a repartir: los cuerpos (índices 0..n−1) y, si la carta tiene casas propias, la Fortuna en el índice
    /// n. Devuelve n.
    /// </summary>
    private int FillAngles(ChartFrame chart, out int count, out double fortune, out bool isDay)
    {
        int n = Math.Min(chart.Count, MaxBodies);
        ReadOnlySpan<BodyPosition> positions = chart.Positions;
        for (int i = 0; i < n; i++) _angles[i] = positions[i].Longitude;
        count = n;
        if (n > 0 && chart.TryGetFortune(out fortune, out isDay)) _angles[count++] = fortune;
        else
        {
            fortune = 0;
            isDay = false;
        }

        if (n > 0 && chart.HasProgressedAngles)
        {
            _angles[count++] = chart.ProgressedAscendant;
            _angles[count++] = chart.ProgressedMidheaven;
        }

        return n;
    }

    /// <summary>Índice del ascendente progresado en el reparto de <see cref="FillAngles"/> (el medio cielo va después).</summary>
    private static int AngleIndex(ChartFrame chart, int n) => chart.TryGetFortune(out _, out _) ? n + 1 : n;

    private void DrawAspects(ChartFrame inner, ChartFrame? outer, double radius)
    {
        // En bi-rueda los aspectos se guardan en la carta de tránsitos (First = tránsito, Second = natal).
        ChartFrame source = outer ?? inner;
        bool biWheel = outer is not null;
        ReadOnlySpan<Aspect> aspects = source.Aspects;
        double endpointRadius = radius - 3;
        BodyRef? active = _selection?.Active;
        for (int i = 0; i < aspects.Length; i++)
        {
            Aspect a = aspects[i];
            if (!source.TryGet(a.First, out BodyPosition first)) continue;
            if (!inner.TryGet(a.Second, out BodyPosition second)) continue;

            // Exactitud respecto al orbe de la definición que detectó el aspecto (no a una tabla fija).
            double exactness = a.Exactness;
            float width = (float)(0.6 + 2.6 * exactness);

            Color color = InstrumentTheme.AspectColor(a.Type);
            color.A = (float)(0.35 + 0.6 * exactness);
            if (active is { } body)
            {
                // Con un cuerpo resaltado, sus aspectos a plena opacidad y el resto atenuado.
                if (body.Touches(a, biWheel)) color.A = 1;
                else color.A *= DimmedAspect;
            }

            Vector2 from = _g.Point(first.Longitude, endpointRadius);
            Vector2 to = _g.Point(second.Longitude, endpointRadius);
            if (a.Type == AspectType.Conjunction)
            {
                DrawCircle(from, width + 2, color, true, -1, true);
                continue;
            }

            if (a.IsApplying)
                DrawLine(from, to, color, width, true);
            else
                DrawDashedLine(from, to, color, width, 6, true, true);
        }
    }

    private void DrawCentered(string text, Vector2 at, int fontSize, float middle, Color color) =>
        GlyphRun.DrawCentered(_font, _canvas, text, at, fontSize, middle, color);
}
