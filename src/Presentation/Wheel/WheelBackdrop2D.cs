using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Timeline;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Wheel;

/// <summary>
/// Capa de fondo de <see cref="ZodiacWheel2D"/>: disco, anillo de signos graduado, círculos, casas y ejes. Es un
/// control hijo dibujado detrás de la rueda que solo se redibuja cuando cambia su geometría (tamaño, tema, longitud
/// de referencia o casas): en Mundial, Natal y las bi-ruedas, donde las casas son fijas o no hay, el tiempo solo
/// redibuja cuerpos y aspectos. En País y Ciudad (casas del instante) se redibuja con cada frame, como antes.
/// </summary>
/// <remarks>Zero-GC: buffers preasignados; las cadenas son estáticas.</remarks>
public partial class WheelBackdrop2D : Control
{
    private static readonly string[] AngleLabels = ["AC", "IC", "DC", "MC"];
    private static readonly string[] HouseNumbers = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12"];

    /// <summary>
    /// Giro de los ejes equinocciales (grados) por debajo del cual no se redibuja: la ayanamsa deriva ~4·10⁻⁵° al día
    /// y 0,002° son 0,02 px a 500 px de radio.
    /// </summary>
    private const double AxisTolerance = 0.002;

    private readonly Vector2[] _ticks = new Vector2[720];
    private readonly string[] _signGlyphs = new string[12];
    private Font _font = null!;
    private WheelGeometry _g;

    // Estado dibujado (lo fija ZodiacWheel2D.Refresh antes de pedir el redibujo).
    private bool _hasChart;
    private bool _biWheel;
    private bool _hasHouses;
    private HouseCusps _houses;
    private double _ayanamsa;

    /// <summary>Número de veces que se ha dibujado (para la verificación por línea de comandos).</summary>
    public int DrawCount { get; private set; }

    public DrawTimer Timer;

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        for (int i = 0; i < 12; i++)
            _signGlyphs[i] = AstroText.SignGlyph((ZodiacSign)i);
        MouseFilter = MouseFilterEnum.Ignore;
        ShowBehindParent = true;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += QueueRedraw;
    }

    /// <summary>
    /// Actualiza lo que el fondo representa y pide redibujarlo solo si cambió. Sin asignaciones.
    /// </summary>
    public void Sync(ChartFrame? inner, bool biWheel)
    {
        bool hasChart = inner is not null;
        bool hasHouses = inner is not null && inner.HasHouses;
        HouseCusps houses = hasHouses ? inner!.Houses : default;
        double ayanamsa = inner?.AyanamsaValue ?? 0;
        if (hasChart == _hasChart && biWheel == _biWheel && hasHouses == _hasHouses &&
            Math.Abs(ayanamsa - _ayanamsa) < AxisTolerance &&
            (!hasHouses || SameHouses(houses, _houses)))
            return;

        _hasChart = hasChart;
        _biWheel = biWheel;
        _hasHouses = hasHouses;
        _houses = houses;
        _ayanamsa = ayanamsa;
        QueueRedraw();
    }

    private static bool SameHouses(in HouseCusps a, in HouseCusps b)
    {
        if (a.Ascendant != b.Ascendant || a.Midheaven != b.Midheaven) return false;
        for (int i = 1; i <= 12; i++)
        {
            if (a[i] != b[i]) return false;
        }

        return true;
    }

    public override void _Draw()
    {
        Timer.Begin();
        DrawCount++;
        _g = new WheelGeometry(Size, _hasHouses ? _houses.Ascendant : 0.0);
        if (_hasChart && _g.IsDrawable) DrawBackdrop();
        Timer.End();
    }

    private void DrawBackdrop()
    {
        var rings = new WheelRings(_g.Radius, _biWheel, _hasHouses);
        DrawCircle(_g.Center, (float)rings.Outer, InstrumentTheme.Surface, true, -1, true);
        DrawSignRing(rings.Outer, rings.Signs);
        DrawDegreeTicks(rings.Signs);
        DrawCircleLine(rings.PlanetsInner, InstrumentTheme.Border, 1);
        if (_biWheel) DrawCircleLine(rings.Split, InstrumentTheme.Border, 1);
        DrawCircle(_g.Center, (float)rings.Aspects, InstrumentTheme.Panel, true, -1, true);
        DrawCircleLine(rings.Aspects, InstrumentTheme.Grid, 1);

        if (_hasHouses)
        {
            DrawHouses(rings.Signs, rings.PlanetsInner, rings.Aspects, _biWheel ? rings.Split : rings.Signs);
        }
        else
        {
            // Sin casas: ejes equinoccial y solsticial del equinoccio verdadero (en sideral quedan desplazados
            // −ayanamsa respecto a 0° del zodiaco sideral).
            DrawAxis(-_ayanamsa, rings.Signs, rings.Aspects, InstrumentTheme.Grid, 1);
            DrawAxis(90 - _ayanamsa, rings.Signs, rings.Aspects, InstrumentTheme.Grid, 1);
        }

        DrawCircle(_g.Center, 2.5f, InstrumentTheme.TextDim, true, -1, true);
    }

    private void DrawSignRing(double r0, double r1)
    {
        double mid = (r0 + r1) / 2;
        float band = (float)(r0 - r1);
        int glyphSize = _g.FontSize(0.052);
        for (int s = 0; s < 12; s++)
        {
            double start = s * 30.0;
            if ((s & 1) == 1)
            {
                // Sombreado alterno de sectores: arco grueso centrado en el anillo.
                double a0 = _g.ScreenAngle(start);
                double a1 = _g.ScreenAngle(start + 30.0);
                DrawArc(_g.Center, (float)mid, (float)a1, (float)a0, 24, InstrumentTheme.SurfaceAlt, band, false);
            }

            DrawLine(_g.Point(start, r0), _g.Point(start, r1), InstrumentTheme.Grid, 1, true);
            DrawCentered(_signGlyphs[s], _g.Point(start + 15.0, mid), glyphSize, InstrumentTheme.TextDim);
        }

        DrawCircleLine(r0, InstrumentTheme.Grid, 1.5f);
        DrawCircleLine(r1, InstrumentTheme.Grid, 1);
    }

    private void DrawDegreeTicks(double r1)
    {
        for (int d = 0; d < 360; d++)
        {
            double length = d % 10 == 0 ? 0.035 : d % 5 == 0 ? 0.022 : 0.011;
            _ticks[2 * d] = _g.Point(d, r1);
            _ticks[2 * d + 1] = _g.Point(d, r1 - _g.Radius * length);
        }

        DrawMultiline(_ticks.AsSpan(), InstrumentTheme.TextFaint, 1, true);
    }

    private void DrawHouses(double r1, double planetsInner, double aspectRadius, double cuspOuter)
    {
        HouseCusps h = _houses;
        int numberSize = _g.FontSize(0.026);
        int labelSize = _g.FontSize(0.03);
        for (int i = 1; i <= 12; i++)
        {
            double cusp = h[i];
            bool angular = i is 1 or 4 or 7 or 10;
            if (!angular)
                DrawLine(_g.Point(cusp, cuspOuter), _g.Point(cusp, aspectRadius), InstrumentTheme.Grid, 1, true);

            double next = h[i == 12 ? 1 : i + 1];
            double middle = cusp + AngleMath.Normalize360(next - cusp) / 2;
            DrawCentered(HouseNumbers[i - 1], _g.Point(middle, (planetsInner + aspectRadius) / 2), numberSize,
                InstrumentTheme.TextFaint);
        }

        // Ejes ASC–DSC e IC–MC: más gruesos y prolongados fuera del anillo de signos, con etiqueta.
        double outside = _g.Radius + _g.Radius * 0.035;
        double label = _g.Radius + _g.Radius * 0.075;
        for (int k = 0; k < 4; k++)
        {
            double angle = k switch
            {
                0 => h.Ascendant,
                1 => h.ImumCoeli,
                2 => h.Descendant,
                _ => h.Midheaven,
            };
            Color color = k is 0 or 3 ? InstrumentTheme.Accent : InstrumentTheme.TextDim;
            DrawLine(_g.Point(angle, aspectRadius), _g.Point(angle, r1), color, k is 0 or 3 ? 2 : 1.5f, true);
            DrawLine(_g.Point(angle, _g.Radius), _g.Point(angle, outside), color, 2, true);
            DrawCentered(AngleLabels[k], _g.Point(angle, label), labelSize, color);
        }
    }

    private void DrawAxis(double longitude, double outerRadius, double innerRadius, Color color, float width)
    {
        DrawLine(_g.Point(longitude, outerRadius), _g.Point(longitude, innerRadius), color, width, true);
        DrawLine(_g.Point(longitude + 180, outerRadius), _g.Point(longitude + 180, innerRadius), color, width, true);
    }

    private void DrawCircleLine(double radius, Color color, float width) =>
        DrawArc(_g.Center, (float)radius, 0, Mathf.Tau, WheelGeometry.CircleSegments(radius), color, width, true);

    private void DrawCentered(string text, Vector2 at, int fontSize, Color color)
    {
        float middle = (_font.GetAscent(fontSize) - _font.GetDescent(fontSize)) / 2;
        GlyphRun.DrawCentered(_font, GetCanvasItem(), text, at, fontSize, middle, color);
    }
}
