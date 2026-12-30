using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Selection;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Tables;

/// <summary>
/// Tablas técnicas de alta densidad dibujadas en <see cref="_Draw"/> con rejilla monoespaciada: cabecera
/// (UT, día juliano, zodiaco), Posiciones (con dignidad esencial, cazimi/combustión y la Parte de la Fortuna),
/// Cúspides I–XII, Estrellas Reales de Persia y Estrellas fijas (carta natal simple) y Aspectos.
/// </summary>
/// <remarks>
/// Zero-GC: las celdas no son nodos; cada fila se escribe en un buffer <c>char[]</c> reutilizado y se dibuja
/// carácter a carácter con <see cref="GlyphRun"/>, a paso fijo (cifras tabulares: los números no vibran al mover
/// el tiempo).
/// <para>Interacción: la fila bajo el puntero se resalta y, a través de <see cref="Selection"/>, también su glifo y
/// sus aspectos en la rueda; un clic la fija. Con un cuerpo resaltado, Aspectos lista solo los suyos.</para>
/// </remarks>
public partial class ChartTable2D : Control
{
    private const int FontSizeBase = 13;

    private readonly char[] _line = new char[160];
    private Font _font = null!;
    private float _advance;
    private float _lineHeight;
    private float _ascent;
    private Rid _canvas;
    private ChartSelection? _selection;
    private DrawTimer _timer;

    // Geometría de las filas de Posiciones del último dibujo (para localizar la fila bajo el puntero).
    private float _rowsTop;
    private int _rowCount;

    /// <summary>Carta cuyas posiciones y aspectos se listan (tránsitos en modo bi-rueda).</summary>
    public ChartFrame? Frame { get; set; }

    /// <summary>Carta natal de referencia en tránsitos (aporta las cúspides); null en carta simple.</summary>
    public ChartFrame? Natal { get; set; }

    /// <summary>Texto fijo de contexto (módulo y lugar). Se asigna en acciones del usuario.</summary>
    /// <summary>Qué es la carta listada sobre <see cref="Natal"/>: cambia los rótulos de la sección de aspectos.</summary>
    public OuterChartKind OuterKind { get; set; }

    /// <summary>
    /// Instante real (día juliano UT) que representa la carta cuando no es el suyo: en progresiones el frame lleva el día
    /// progresado y la cabecera muestra los dos. <c>NaN</c> = el del frame.
    /// </summary>
    public double RealJulianDayUt { get; set; } = double.NaN;

    public string Title { get; set; } = string.Empty;

    /// <summary>Texto fijo con el sistema de casas.</summary>
    public string HouseSystemName { get; set; } = string.Empty;

    /// <summary>
    /// Si no es <c>NaN</c>, la cabecera muestra también la hora civil del lugar: UT más este desfase (segundos al
    /// este de Greenwich; lo mantiene el propietario, que conoce la zona horaria).
    /// </summary>
    public double LocalOffsetSeconds { get; set; } = double.NaN;

    /// <summary>Cuerpo señalado y fijado, compartido con la rueda. Asignar una vez.</summary>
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

    /// <summary>Tiempo de dibujo acumulado (µs), para la verificación por línea de comandos.</summary>
    public double DrawMicroseconds => _timer.TotalMicroseconds;

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        _advance = _font.GetCharSize('0', FontSizeBase).X;
        _lineHeight = MathF.Ceiling(_font.GetHeight(FontSizeBase) + 3);
        _ascent = _font.GetAscent(FontSizeBase);
        Resized += QueueRedraw;
        MouseFilter = MouseFilterEnum.Stop;
        MouseExited += OnMouseExited;
    }

    public override void _ExitTree() => Selection = null;

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            _selection?.SetHovered(RowAt(motion.Position));
        }
        else if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            GetViewport().GuiReleaseFocus();
            _selection?.TogglePinned(RowAt(click.Position));
            AcceptEvent();
        }
    }

    private void OnMouseExited() => _selection?.SetHovered(null);

    /// <summary>Cuerpo de la fila de Posiciones bajo el puntero (las filas son de la carta listada, nunca de la fija).</summary>
    private BodyRef? RowAt(Vector2 position)
    {
        ChartFrame? frame = Frame;
        if (frame is null || _rowCount == 0 || position.Y < _rowsTop || position.X > 14 + _advance * 94) return null;
        int row = (int)((position.Y - _rowsTop) / _lineHeight);
        return row < _rowCount && row < frame.Count ? new BodyRef(frame.Positions[row].Body, false) : null;
    }

    /// <summary>Número de veces que se ha dibujado (para la verificación por línea de comandos).</summary>
    public int DrawCount { get; private set; }

    public override void _Draw()
    {
        _timer.Begin();
        DrawCount++;
        _canvas = GetCanvasItem();
        DrawTable();
        _timer.End();
    }

    private void DrawTable()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Panel);
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Border, false, 1);
        ChartFrame? frame = Frame;
        if (frame is null) return;

        float x = 14;
        float y = 12;
        DrawString(_font, new Vector2(x, y + _ascent), Title, HorizontalAlignment.Left, -1, FontSizeBase + 1,
            InstrumentTheme.Text);
        y += _lineHeight + 2;
        y = DrawHeader(frame, x, y);
        y += 6;
        y = DrawPositions(frame, x, y);
        y += 8;
        ChartFrame cuspSource = Natal ?? frame;
        if (cuspSource.HasHouses)
        {
            y = DrawCusps(cuspSource, x, y);
            y += 8;
        }

        // Estrellas Reales y fijas solo en la carta simple fija (Natal): en bi-rueda el espacio es para los aspectos.
        if (Natal is null && (frame.RoyalStarCount > 0 || frame.FixedStarCount > 0))
        {
            y = DrawStars(frame, x, y);
            y += 8;
        }

        DrawAspects(frame, x, y);
    }

    private float DrawHeader(ChartFrame frame, float x, float y)
    {
        Span<char> l = _line;
        bool progressed = !double.IsNaN(RealJulianDayUt);
        double jd = progressed ? RealJulianDayUt : frame.JulianDayUt;
        int n = CharFormat.Write("UT ", l);
        n += CharFormat.WriteDateTime(jd, l[n..]);
        n += CharFormat.Write("   JD ", l[n..]);
        n += CharFormat.WriteFixed(jd, 6, 1, false, l[n..]);
        DrawChars(x, y, l[..n], InstrumentTheme.Text);
        if (progressed)
        {
            // El cielo que se lista es el del día progresado (un día de efemérides por año de vida).
            float used = _advance * (n + 3);
            n = CharFormat.Write("día progresado UT ", l);
            n += CharFormat.WriteDateTime(frame.JulianDayUt, l[n..]);
            DrawChars(x + used, y, l[..n], InstrumentTheme.Accent);
        }

        y += _lineHeight;

        if (frame.Zodiac.IsSidereal)
        {
            DrawLabel(x, y, "Sideral · ", InstrumentTheme.Accent, out float used);
            DrawLabel(x + used, y, AstroText.AyanamsaName(frame.Zodiac.Ayanamsa), InstrumentTheme.Accent,
                out float used2);
            n = CharFormat.Write("  ayanamsa ", l);
            n += Dms.FormatSigned(frame.AyanamsaValue, l[n..]);
            DrawChars(x + used + used2, y, l[..n], InstrumentTheme.TextDim);
        }
        else
        {
            DrawLabel(x, y, "Tropical", InstrumentTheme.Accent, out _);
        }

        double offset = LocalOffsetSeconds;
        if (!double.IsNaN(offset))
        {
            // Hora civil del lugar, alineada a la derecha de la rejilla: «hora local AAAA-MM-DD HH:MM:SS UTC±HH:MM».
            n = CharFormat.Write("hora local ", l);
            n += CharFormat.WriteDateTime(jd + offset / 86400.0, l[n..]);
            n += CharFormat.Write(" UTC", l[n..]);
            long seconds = (long)Math.Round(Math.Abs(offset), MidpointRounding.AwayFromZero);
            l[n++] = offset < 0 ? '−' : '+';
            n += CharFormat.WriteInt(seconds / 3600, 2, l[n..]);
            l[n++] = ':';
            n += CharFormat.WriteInt(seconds / 60 % 60, 2, l[n..]);
            if (seconds % 60 != 0)
            {
                // Hora local media: el desfase (longitud / 15°) no suele ser un minuto entero.
                l[n++] = ':';
                n += CharFormat.WriteInt(seconds % 60, 2, l[n..]);
            }

            DrawChars(x + _advance * (93 - n), y, l[..n], InstrumentTheme.TextDim);
        }

        return y + _lineHeight;
    }

    private float DrawPositions(ChartFrame frame, float x, float y)
    {
        DrawSectionTitle(x, y, "POSICIONES");
        y += _lineHeight;
        DrawColumnHeaders(x, y);
        y += _lineHeight;

        ReadOnlySpan<BodyPosition> positions = frame.Positions;
        ReadOnlySpan<int> houses = frame.HouseOfBody;
        bool hasHouses = (Natal ?? frame).HasHouses;
        bool hasSun = frame.TryGet(CelestialBody.Sun, out BodyPosition sun);
        Span<char> l = _line;
        _rowsTop = y;
        _rowCount = positions.Length;
        BodyRef? active = _selection?.Active;
        BodyRef? pinned = _selection?.Pinned;
        for (int i = 0; i < positions.Length; i++)
        {
            CelestialBody rowBody = positions[i].Body;
            var rowRect = new Rect2(x - 4, y - 1, _advance * 93 + 8, _lineHeight);
            if (active is { Fixed: false } a && a.Body == rowBody)
                DrawRect(rowRect, InstrumentTheme.AccentDim);
            else if ((i & 1) == 1)
                DrawRect(rowRect, InstrumentTheme.Surface);
            if (pinned is { Fixed: false } pin && pin.Body == rowBody)
                DrawRect(new Rect2(x - 4, y - 1, 2, _lineHeight), InstrumentTheme.Accent);

            BodyPosition p = positions[i];
            Dms dms = Dms.FromLongitude(p.Longitude);
            Color tint = p.IsRetrograde ? InstrumentTheme.Warm : InstrumentTheme.Text;
            DrawLabel(x, y, AstroText.BodyGlyph(p.Body), tint, out _);
            DrawLabel(x + _advance * 2, y, AstroText.Body(p.Body), InstrumentTheme.Text, out _);
            DrawLabel(x + _advance * 16, y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim, out _);

            int n = CharFormat.PadTo(l, 0, 19);
            n += dms.FormatInSign(l[n..]);
            n = CharFormat.PadTo(l, n, 33);
            DrawChars(x, y, l[..n], InstrumentTheme.Text);

            if (hasHouses)
                DrawLabel(x + _advance * 33, y, AstroText.House(houses[i]), InstrumentTheme.TextDim, out _);

            n = 0;
            n += CharFormat.WriteFixed(AngleMath.Normalize360(p.Longitude), 4, 3, false, l[n..]);
            l[n++] = '°';
            n = CharFormat.PadTo(l, n, 12);
            n += Dms.FormatSigned(p.Latitude, l[n..]);
            n = CharFormat.PadTo(l, n, 23);
            n += Dms.FormatSigned(p.Declination, l[n..]);
            n = CharFormat.PadTo(l, n, 34);
            n += CharFormat.WriteFixed(p.LongitudeSpeed, 4, 1, true, l[n..]);
            n = CharFormat.PadTo(l, n, 45);
            DrawChars(x + _advance * 38, y, l[..n], InstrumentTheme.Text);
            DrawLabel(x + _advance * 83, y, p.IsRetrograde ? "Rx" : "D", tint, out _);
            DrawLabel(x + _advance * 86, y, AstroText.DignityShort(Dignities.Of(p.Body, dms.Sign)),
                InstrumentTheme.TextDim, out _);
            if (hasSun)
                DrawLabel(x + _advance * 90, y, AstroText.SolarProximityShort(Dignities.SolarProximityOf(p, sun.Longitude)),
                    InstrumentTheme.Warm, out _);
            y += _lineHeight;
        }

        // Parte de la Fortuna: de la propia carta si tiene casas; en bi-rueda, la de la carta fija.
        ChartFrame? fortuneSource = frame.HasHouses ? frame : Natal;
        if (fortuneSource is not null && fortuneSource.TryGetFortune(out double fortune, out bool isDay))
        {
            Dms dms = Dms.FromLongitude(fortune);
            DrawLabel(x, y, "⊗", InstrumentTheme.TextDim, out _);
            DrawLabel(x + _advance * 2, y, fortuneSource == frame ? "Fortuna" : "Fortuna nat.", InstrumentTheme.Text, out _);
            DrawLabel(x + _advance * 16, y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim, out _);
            int n = CharFormat.PadTo(l, 0, 19);
            n += dms.FormatInSign(l[n..]);
            DrawChars(x, y, l[..n], InstrumentTheme.Text);
            if (hasHouses)
                DrawLabel(x + _advance * 33, y, AstroText.House(fortuneSource == frame
                    ? frame.Houses.HouseOf(fortune)
                    : Natal!.Houses.HouseOf(fortune)), InstrumentTheme.TextDim, out _);
            n = CharFormat.WriteFixed(AngleMath.Normalize360(fortune), 4, 3, false, l);
            l[n++] = '°';
            DrawChars(x + _advance * 38, y, l[..n], InstrumentTheme.Text);
            DrawLabel(x + _advance * 50, y, isDay ? "carta diurna" : "carta nocturna", InstrumentTheme.TextDim, out _);
            y += _lineHeight;
        }

        if (frame.HasProgressedAngles)
        {
            y = DrawProgressedAngle(x, y, "AC", "ASC prog.", frame.ProgressedAscendant, hasHouses);
            y = DrawProgressedAngle(x, y, "MC", "MC prog.", frame.ProgressedMidheaven, hasHouses);
        }

        return y;
    }

    /// <summary>Fila de un ángulo progresado: signo, posición, casa natal en que cae y longitud 0–360°.</summary>
    private float DrawProgressedAngle(float x, float y, string mark, string name, double longitude, bool hasHouses)
    {
        Span<char> l = _line;
        Dms dms = Dms.FromLongitude(longitude);
        DrawLabel(x, y, mark, InstrumentTheme.Accent, out _);
        DrawLabel(x + _advance * 3, y, name, InstrumentTheme.Text, out _);
        DrawLabel(x + _advance * 16, y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim, out _);
        int n = CharFormat.PadTo(l, 0, 19);
        n += dms.FormatInSign(l[n..]);
        DrawChars(x, y, l[..n], InstrumentTheme.Text);
        if (hasHouses && Natal is not null)
            DrawLabel(x + _advance * 33, y, AstroText.House(Natal.Houses.HouseOf(longitude)), InstrumentTheme.TextDim, out _);
        n = CharFormat.WriteFixed(AngleMath.Normalize360(longitude), 4, 3, false, l);
        l[n++] = '°';
        DrawChars(x + _advance * 38, y, l[..n], InstrumentTheme.Text);
        DrawLabel(x + _advance * 50, y, "arco solar", InstrumentTheme.TextDim, out _);
        return y + _lineHeight;
    }

    // Bloques de estrellas lado a lado (en caracteres): Reales a la izquierda, fijas a la derecha.
    private const int StarBlockWidth = 46;
    private static readonly string[] GuardianLetters = ["E", "N", "O", "S"];

    /// <summary>
    /// Las cuatro Estrellas Reales de Persia (con el punto cardinal que custodiaban: E, N, O, S) y, en un bloque aparte a
    /// la derecha, las estrellas fijas de la carta: signo y ° ' ", casa y el cuerpo de la carta en conjunción (orbe ≤ 1°).
    /// Lado a lado para no quitar filas a los aspectos; longitud, latitud y declinación completas en la vista Estrellas.
    /// </summary>
    private float DrawStars(ChartFrame chart, float x, float y)
    {
        float right = x + _advance * StarBlockWidth;
        ReadOnlySpan<FixedStarPosition> royal = chart.RoyalStars;
        ReadOnlySpan<FixedStarPosition> fixedStars = chart.FixedStars;
        if (royal.Length > 0)
        {
            DrawSectionTitle(x, y, "ESTRELLAS REALES DE PERSIA");
            DrawLabel(x + _advance * 27, y, "E·N·O·S", InstrumentTheme.TextFaint, out _);
        }

        float fixedX = royal.Length > 0 ? right : x;
        if (fixedStars.Length > 0)
        {
            DrawSectionTitle(fixedX, y, "ESTRELLAS FIJAS");
            DrawLabel(fixedX + _advance * 16, y, "☌ orbe ≤ 1°", InstrumentTheme.TextFaint, out _);
        }

        y += _lineHeight;
        for (int i = 0; i < royal.Length; i++)
        {
            int index = RoyalStars.IndexOfSwissName(royal[i].Name);
            if (index < 0) continue;
            float ry = y + i * _lineHeight;
            DrawLabel(x, ry, AstroText.RoyalStar(index), InstrumentTheme.Accent, out _);
            DrawLabel(x + _advance * 10, ry, GuardianLetters[index], InstrumentTheme.TextDim, out _);
            DrawStarColumns(chart, royal[i], x, ry);
        }

        for (int i = 0; i < fixedStars.Length; i++)
        {
            float ry = y + i * _lineHeight;
            // Nombre tradicional sin la designación de Bayer («Algol,bePer» → «Algol»).
            ReadOnlySpan<char> name = fixedStars[i].Name;
            int comma = name.IndexOf(',');
            name = comma >= 0 ? name[..comma] : name;
            DrawChars(fixedX, ry, name.Length > 11 ? name[..11] : name, InstrumentTheme.Text);
            DrawStarColumns(chart, fixedStars[i], fixedX, ry);
        }

        return y + Math.Max(royal.Length, fixedStars.Length) * _lineHeight;
    }

    /// <summary>Signo y ° ' ", casa y conjunción de una fila de estrella (bloque de <see cref="StarBlockWidth"/>).</summary>
    private void DrawStarColumns(ChartFrame chart, in FixedStarPosition star, float x, float y)
    {
        Span<char> l = _line;
        Dms dms = Dms.FromLongitude(star.Longitude);
        DrawLabel(x + _advance * 12, y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim, out _);
        int n = dms.FormatInSign(l);
        DrawChars(x + _advance * 14, y, l[..n], InstrumentTheme.Text);
        if (chart.HasHouses)
            DrawLabel(x + _advance * 25, y, AstroText.House(chart.Houses.HouseOf(star.Longitude)),
                InstrumentTheme.TextDim, out _);

        int best = StarConjunction.Nearest(chart.Positions, star.Longitude, StarConjunction.DefaultOrb, out double orb);
        if (best < 0) return;
        DrawLabel(x + _advance * 30, y, "☌", InstrumentTheme.AspectColor(AspectType.Conjunction), out _);
        DrawLabel(x + _advance * 32, y, AstroText.BodyGlyph(chart.Positions[best].Body), InstrumentTheme.Text, out _);
        long seconds = (long)Math.Round(orb * 3600, MidpointRounding.AwayFromZero);
        n = CharFormat.WriteInt(seconds / 60, 2, l);
        l[n++] = '\'';
        n += CharFormat.WriteInt(seconds % 60, 2, l[n..]);
        l[n++] = '"';
        DrawChars(x + _advance * 34, y, l[..n], InstrumentTheme.Text);
    }

    private void DrawColumnHeaders(float x, float y)
    {
        Color c = InstrumentTheme.TextFaint;
        DrawLabel(x, y, "Cuerpo", c, out _);
        DrawLabel(x + _advance * 16, y, "Signo ° ' \"", c, out _);
        DrawLabel(x + _advance * 33, y, "Casa", c, out _);
        DrawLabel(x + _advance * 38, y, "Long.360°", c, out _);
        DrawLabel(x + _advance * 50, y, "Latitud", c, out _);
        DrawLabel(x + _advance * 61, y, "Declin.", c, out _);
        DrawLabel(x + _advance * 72, y, "Vel.°/día", c, out _);
        DrawLabel(x + _advance * 83, y, "Mv", c, out _);
        DrawLabel(x + _advance * 86, y, "Dig", c, out _);
        DrawLabel(x + _advance * 90, y, "Sol", c, out _);
    }

    private float DrawCusps(ChartFrame chart, float x, float y)
    {
        DrawSectionTitle(x, y, "CÚSPIDES");
        DrawLabel(x + _advance * 10, y, HouseSystemName, InstrumentTheme.TextFaint, out _);
        y += _lineHeight;
        HouseCusps h = chart.Houses;
        for (int row = 0; row < 6; row++)
        {
            for (int col = 0; col < 2; col++)
            {
                int house = row + 1 + col * 6;
                float cx = x + col * _advance * 32;
                DrawLabel(cx, y, AstroText.House(house), InstrumentTheme.TextDim, out _);
                DrawZodiacal(cx + _advance * 5, y, h[house]);
            }

            y += _lineHeight;
        }

        DrawLabel(x, y, "Vértex", InstrumentTheme.TextDim, out _);
        DrawZodiacal(x + _advance * 7, y, h.Vertex);
        DrawLabel(x + _advance * 32, y, "ARMC", InstrumentTheme.TextDim, out _);
        Span<char> l = _line;
        int n = CharFormat.WriteFixed(h.Armc, 4, 3, false, l);
        l[n++] = '°';
        DrawChars(x + _advance * 37, y, l[..n], InstrumentTheme.Text);
        return y + _lineHeight;
    }

    private void DrawAspects(ChartFrame frame, float x, float y)
    {
        // Con un cuerpo resaltado (señalado o fijado) se listan solo sus aspectos.
        bool biWheel = Natal is not null;
        BodyRef? active = _selection?.Active;
        ReadOnlySpan<Aspect> aspects = frame.Aspects;
        int total = aspects.Length;
        if (active is { } body)
        {
            total = 0;
            for (int i = 0; i < aspects.Length; i++)
            {
                if (body.Touches(aspects[i], biWheel)) total++;
            }

            bool ofFixed = biWheel && !body.Fixed && OuterKind != OuterChartKind.Transit;
            DrawSectionTitle(x, y, !biWheel ? "ASPECTOS DE" : body.Fixed ? "ASPECTOS SOBRE NATAL"
                : OuterKind == OuterChartKind.SolarReturn ? "ASPECTOS DE LA REVOLUCIÓN"
                : OuterKind == OuterChartKind.Progression ? "ASPECTOS DE LA PROGRESIÓN" : "ASPECTOS DEL TRÁNSITO");
            float tx = x + _advance * (ofFixed ? 26 : biWheel ? 22 : 12);
            DrawLabel(tx, y, AstroText.BodyGlyph(body.Body), InstrumentTheme.Text, out _);
            DrawLabel(tx + _advance * 2, y, AstroText.Body(body.Body), InstrumentTheme.Text, out _);
        }
        else
        {
            DrawSectionTitle(x, y, !biWheel ? "ASPECTOS"
                : OuterKind == OuterChartKind.SolarReturn ? "ASPECTOS REVOLUCIÓN → NATAL"
                : OuterKind == OuterChartKind.Progression ? "ASPECTOS PROGRESIÓN → NATAL" : "ASPECTOS TRÁNSITO → NATAL");
        }

        y += _lineHeight;
        if (total == 0)
        {
            DrawLabel(x, y, "Sin aspectos mayores dentro de orbe.", InstrumentTheme.TextFaint, out _);
            return;
        }

        float bottom = Size.Y - _lineHeight;
        int columnWidth = 31;
        int rows = Math.Max(1, (int)((bottom - y) / _lineHeight));
        Span<char> l = _line;
        // Tres columnas; si no caben todos, la última celda indica cuántos faltan (los de mayor orbe).
        int capacity = rows * 3;
        int shown = total <= capacity ? total : capacity - 1;
        if (shown < total)
        {
            int n = CharFormat.Write("+", l);
            n += CharFormat.WriteInt(total - shown, 1, l[n..]);
            n += CharFormat.Write(" con más orbe", l[n..]);
            DrawChars(x + 2 * columnWidth * _advance, y + (rows - 1) * _lineHeight, l[..n], InstrumentTheme.TextDim);
        }

        int cell = 0;
        for (int i = 0; i < aspects.Length && cell < shown; i++)
        {
            Aspect a = aspects[i];
            if (active is { } only && !only.Touches(a, biWheel)) continue;
            int column = cell / rows;
            float cx = x + column * columnWidth * _advance;
            float cy = y + (cell % rows) * _lineHeight;
            cell++;
            Color color = InstrumentTheme.AspectColor(a.Type);
            DrawLabel(cx, cy, AstroText.BodyGlyph(a.First), biWheel ? InstrumentTheme.Accent : InstrumentTheme.Text,
                out _);
            DrawLabel(cx + _advance * 2, cy, AstroText.AspectGlyph(a.Type), color, out _);
            DrawLabel(cx + _advance * 4, cy, AstroText.BodyGlyph(a.Second), InstrumentTheme.Text, out _);
            int n = CharFormat.PadTo(l, 0, 7);
            int start = n;
            n += Dms.FormatSigned(a.Orb, l[n..]);
            l[start] = ' '; // el orbe es un valor absoluto: sin signo
            n = CharFormat.PadTo(l, n, 19);
            DrawChars(cx, cy, l[..n], InstrumentTheme.Text);
            DrawLabel(cx + _advance * 19, cy, a.IsApplying ? "Aplic." : "Separ.",
                a.IsApplying ? InstrumentTheme.Text : InstrumentTheme.TextDim, out _);
        }
    }

    private void DrawZodiacal(float x, float y, double longitude)
    {
        Dms dms = Dms.FromLongitude(longitude);
        Span<char> l = _line;
        int n = dms.FormatInSign(l);
        DrawChars(x, y, l[..n], InstrumentTheme.Text);
        DrawLabel(x + _advance * (n + 1), y, AstroText.SignGlyph(dms.Sign), InstrumentTheme.TextDim, out _);
        DrawLabel(x + _advance * (n + 3), y, AstroText.Sign(dms.Sign), InstrumentTheme.TextDim, out _);
    }

    private void DrawSectionTitle(float x, float y, string title)
    {
        DrawLabel(x, y, title, InstrumentTheme.Accent, out _);
    }

    /// <summary>Texto fijo (cadena estática) en la posición de rejilla.</summary>
    private void DrawLabel(float x, float y, string text, Color color, out float width)
    {
        GlyphRun.Draw(_font, _canvas, x, y + _ascent, text, _advance, FontSizeBase, color);
        width = text.Length * _advance;
    }

    /// <summary>Texto variable carácter a carácter, a paso fijo (sin asignaciones).</summary>
    private void DrawChars(float x, float y, ReadOnlySpan<char> text, Color color) =>
        GlyphRun.Draw(_font, _canvas, x, y + _ascent, text, _advance, FontSizeBase, color);
}
