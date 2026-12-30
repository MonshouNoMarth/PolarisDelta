using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Map;

/// <summary>
/// Capa dinámica de <see cref="WorldMap2D"/>: líneas de astrocartografía del instante (MC, IC, ascendente y
/// descendente de cada cuerpo elegido), Espacio Local desde la ciudad, línea central del eclipse solar cercano (con
/// el punto de la sombra en el instante) y la latitud/longitud bajo el puntero. Se redibuja en cada frame en que se
/// mueve el tiempo sin tocar la capa base (costas y fronteras), que Godot conserva grabada.
/// </summary>
/// <remarks>
/// Zero-GC: los segmentos se proyectan en arrays de <see cref="Vector2"/> preasignados (uno por cuerpo y curva) y se
/// dibujan con <c>DrawMultiline</c>; los huecos se rellenan con segmentos degenerados fuera de la vista. Las curvas
/// que cruzan el antimeridiano se parten en ±180° interpolando la latitud.
/// <para>Rótulos sin solapes: cada rótulo reserva su rectángulo en <see cref="_placed"/> (preasignado). Los de MC e IC
/// bajan (o suben) una fila cuando el sitio junto al borde está ocupado; los de AC y DC se colocan sobre su curva en
/// el punto visible más cercano al centro del marco que quede libre, así que siguen a la vista al ampliar el mapa.
/// Si no cabe, la línea se dibuja sin rótulo.</para>
/// </remarks>
public partial class AstroMapOverlay2D : Control
{
    private const int FontSizeBase = 12;
    private const int Slots = 16;
    private const int SegmentCapacity = 4 * AstroCartography.MaxCurvePoints;
    private static readonly Vector2 OffScreen = new(-100000, -100000);

    // Rótulo de línea: glifo del cuerpo + ángulo en pequeño («☉ MC»).
    private const float LabelWidth = 34;
    private const float LabelHeight = FontSizeBase + 3;
    private const int MeridianRows = 5;
    private const int CurveCandidates = 48;

    private readonly Rect2[] _placed = new Rect2[Slots * 4];
    private int _placedCount;

    private readonly Vector2[][] _ascendant = new Vector2[Slots][];
    private readonly Vector2[][] _descendant = new Vector2[Slots][];
    private readonly Vector2[] _ascendantLabel = new Vector2[Slots];
    private readonly Vector2[] _descendantLabel = new Vector2[Slots];
    private readonly Vector2[][] _localSpace = new Vector2[Slots][];
    private Vector2[] _eclipse = [];
    private EclipsePath? _eclipsePath;
    private string _eclipseLabel = string.Empty;
    private readonly bool[] _enabled = new bool[32];
    private readonly char[] _hover = new char[32];
    private int _hoverLength;
    private Font _font = null!;
    private float _ascent;
    private WorldMap2D _map = null!;
    private AstroMapLines? _lines;

    /// <summary>Dibujar las líneas del horizonte (ascendente y descendente).</summary>
    public bool ShowHorizon { get; set; } = true;

    /// <summary>Dibujar las líneas del meridiano (MC e IC).</summary>
    public bool ShowMeridian { get; set; } = true;

    /// <summary>Dibujar el Espacio Local (círculos máximos desde la ciudad en la dirección de cada cuerpo).</summary>
    public bool ShowLocalSpace { get; set; }

    /// <summary>Dibujar la línea central del eclipse solar (si hay uno cargado).</summary>
    public bool ShowEclipse { get; set; } = true;

    public int DrawCount { get; private set; }

    internal void Attach(WorldMap2D map)
    {
        _map = map;
        _font = InstrumentTheme.Mono;
        _ascent = _font.GetAscent(FontSizeBase);
        for (int i = 0; i < Slots; i++)
        {
            _ascendant[i] = new Vector2[SegmentCapacity];
            _descendant[i] = new Vector2[SegmentCapacity];
            _localSpace[i] = new Vector2[4 * LocalSpace.GreatCirclePoints];
        }

        foreach (CelestialBody body in CelestialBodies.Planets)
            _enabled[(int)body] = true;
    }

    public bool IsEnabled(CelestialBody body) => _enabled[(int)body];

    public void SetEnabled(CelestialBody body, bool enabled)
    {
        _enabled[(int)body] = enabled;
        QueueRedraw();
    }

    /// <summary>Líneas a dibujar (las recalcula quien las posee; aquí solo se leen). Null las oculta.</summary>
    public void SetLines(AstroMapLines? lines)
    {
        _lines = lines;
        QueueRedraw();
    }

    /// <summary>Eclipse solar a dibujar (acción puntual: reserva el array de la línea). Null lo quita.</summary>
    public void SetEclipsePath(EclipsePath? path, string label)
    {
        _eclipsePath = path;
        _eclipseLabel = label;
        int needed = path is null ? 0 : 4 * Math.Max(path.Count, 1);
        if (_eclipse.Length != needed) _eclipse = new Vector2[needed];
        QueueRedraw();
    }

    /// <summary>Texto de la posición bajo el puntero (sin asignar); con longitud 0 se oculta.</summary>
    internal void SetHover(bool inside, double latitude, double longitude)
    {
        int previous = _hoverLength;
        if (!inside)
        {
            _hoverLength = 0;
        }
        else
        {
            Span<char> l = _hover;
            int n = CharFormat.WriteFixed(Math.Abs(latitude), 2, 2, false, l);
            l[n++] = latitude < 0 ? 'S' : 'N';
            l[n++] = ' ';
            n += CharFormat.WriteFixed(Math.Abs(longitude), 2, 3, false, l[n..]);
            l[n++] = longitude < 0 ? 'W' : 'E';
            _hoverLength = n;
        }

        if (_hoverLength != 0 || previous != 0) QueueRedraw();
    }

    public override void _Draw()
    {
        DrawCount++;
        Rect2 area = _map.Area;
        _placedCount = 0;
        if (_lines is not null && area.Size.X > 2)
        {
            Color meridian = InstrumentTheme.Accent;
            Color meridianLow = meridian;
            meridianLow.A *= 0.5f;
            Color horizon = InstrumentTheme.Warm;
            Color horizonLow = horizon;
            horizonLow.A *= 0.55f;

            for (int i = 0; i < _lines.Count && i < Slots; i++)
            {
                CelestialBody body = _lines.BodyAt(i);
                if ((int)body >= _enabled.Length || !_enabled[(int)body]) continue;
                string glyph = AstroText.BodyGlyph(body);

                if (ShowMeridian)
                {
                    float mc = _map.X(_lines.MidheavenLongitude(i));
                    float ic = _map.X(_lines.ImumCoeliLongitude(i));
                    DrawLine(new Vector2(mc, area.Position.Y), new Vector2(mc, area.End.Y), meridian, 1.4f);
                    DrawLine(new Vector2(ic, area.Position.Y), new Vector2(ic, area.End.Y), meridianLow, 1.0f);
                    MeridianLabel(area, mc, top: true, glyph, "MC", meridian);
                    MeridianLabel(area, ic, top: false, glyph, "IC", meridianLow);
                }

                if (ShowHorizon)
                {
                    ReadOnlySpan<double> lat = _lines.CurveLatitudes(i);
                    Project(lat, _lines.AscendantLongitudes(i), _ascendant[i], out _ascendantLabel[i]);
                    Project(lat, _lines.DescendantLongitudes(i), _descendant[i], out _descendantLabel[i]);
                    DrawMultiline(_ascendant[i], horizon, 1.4f, true);
                    DrawMultiline(_descendant[i], horizonLow, 1.0f, true);
                    CurveLabel(area, lat, _lines.AscendantLongitudes(i), new Vector2(3, -FontSizeBase - 2), glyph, "AC",
                        horizon);
                    CurveLabel(area, lat, _lines.DescendantLongitudes(i), new Vector2(3, 2), glyph, "DC", horizonLow);
                }
            }

            if (ShowLocalSpace && _lines.HasLocalSpace)
            {
                Color space = InstrumentTheme.AspectDistinct(AspectType.Opposition);
                GeoLocation origin = _lines.LocalSpaceOrigin;
                for (int i = 0; i < _lines.Count && i < Slots; i++)
                {
                    CelestialBody body = _lines.BodyAt(i);
                    if ((int)body >= _enabled.Length || !_enabled[(int)body]) continue;
                    ReadOnlySpan<double> lat = _lines.LocalSpaceLatitudes(i);
                    ReadOnlySpan<double> lon = _lines.LocalSpaceLongitudes(i);
                    Project(lat, lon, _localSpace[i], out _);
                    DrawMultiline(_localSpace[i], space, 1.0f, true);
                    // Rótulo a 12° del lugar en la dirección del cuerpo.
                    LocalSpace.Destination(origin.Latitude, origin.Longitude, _lines.AzimuthAt(i), 12, out double la,
                        out double lo);
                    Vector2 p = Point(lo, la);
                    DrawString(_font, new Vector2(p.X + 2, p.Y + _ascent / 2), AstroText.BodyGlyph(body),
                        HorizontalAlignment.Left, -1, FontSizeBase, space);
                }
            }

        }

        if (ShowEclipse && _eclipsePath is not null)
            DrawEclipse(area);

        // Con aumento las líneas desbordan el marco: se tapa lo de fuera y la leyenda se dibuja después, encima.
        WorldMap2D.DrawFrameMask(this, area, Size);
        DrawRect(area, InstrumentTheme.Border, false, 1);
        if (_lines is not null && area.Size.X > 2)
        {
            Color meridian = InstrumentTheme.Accent;
            Color meridianLow = meridian;
            meridianLow.A *= 0.5f;
            Color horizon = InstrumentTheme.Warm;
            Color horizonLow = horizon;
            horizonLow.A *= 0.55f;
            Legend(area, meridian, meridianLow, horizon, horizonLow);
        }

        if (_hoverLength > 0)
        {
            float x = area.Position.X + 4;
            float y = area.End.Y - 6 - FontSizeBase;
            float advance = _font.GetCharSize('0', FontSizeBase).X;
            for (int i = 0; i < _hoverLength; i++)
            {
                if (_hover[i] == ' ') continue;
                DrawString(_font, new Vector2(x + i * advance, y + _ascent), TextCache.Char(_hover[i]),
                    HorizontalAlignment.Left, -1, FontSizeBase, InstrumentTheme.TextDim);
            }
        }
    }

    /// <summary>Línea central, lugar del máximo, rótulo y, durante la fase central, el punto de la sombra.</summary>
    private void DrawEclipse(Rect2 area)
    {
        EclipsePath path = _eclipsePath!;
        Color color = InstrumentTheme.TextStrong;
        if (path.Count > 1)
        {
            Project(path.Latitudes, path.Longitudes, _eclipse, out _);
            DrawMultiline(_eclipse, color, 2.0f, true);
        }

        Eclipse e = path.Eclipse;
        Vector2 max = Point(e.MaximumLongitude, e.MaximumLatitude);
        DrawArc(max, 4, 0, MathF.Tau, 16, color, 1.5f, true);
        DrawString(_font, new Vector2(max.X + 7, max.Y + _ascent + 4), _eclipseLabel, HorizontalAlignment.Left, -1,
            FontSizeBase - 1, color);

        if (_lines is not null && path.TryInterpolate(_lines.JulianDayUt, out double lat, out double lon))
        {
            Vector2 p = Point(lon, lat);
            DrawCircle(p, 5, InstrumentTheme.Error);
            DrawArc(p, 8, 0, MathF.Tau, 20, InstrumentTheme.Error, 1.2f, true);
        }
    }

    /// <summary>
    /// Proyecta una curva a pares de puntos para <c>DrawMultiline</c>, partiendo en ±180° los tramos que cruzan el
    /// antimeridiano. <paramref name="label"/> es el punto más cercano al ecuador (donde se rotula).
    /// </summary>
    private void Project(ReadOnlySpan<double> lat, ReadOnlySpan<double> lon, Vector2[] points, out Vector2 label)
    {
        int n = 0;
        int best = 0;
        for (int k = 0; k < lat.Length; k++)
        {
            if (Math.Abs(lat[k]) < Math.Abs(lat[best])) best = k;
            if (k == 0 || n + 4 > points.Length) continue;

            double lon0 = lon[k - 1];
            double lon1 = lon0 + AngleMath.Normalize180(lon[k] - lon0);
            if (lon1 > 180 || lon1 < -180)
            {
                double edge = lon1 > 180 ? 180 : -180;
                double t = (edge - lon0) / (lon1 - lon0);
                double latEdge = lat[k - 1] + t * (lat[k] - lat[k - 1]);
                points[n++] = Point(lon0, lat[k - 1]);
                points[n++] = Point(edge, latEdge);
                points[n++] = Point(-edge, latEdge);
                points[n++] = Point(lon[k], lat[k]);
            }
            else
            {
                points[n++] = Point(lon0, lat[k - 1]);
                points[n++] = Point(lon1, lat[k]);
            }
        }

        for (int k = n; k < points.Length; k++)
            points[k] = OffScreen;
        label = lat.Length > 0 ? Point(lon[best], lat[best]) : OffScreen;
    }

    /// <summary>Reserva el rectángulo si no pisa ningún rótulo ya colocado. Sin asignaciones.</summary>
    private bool TryPlace(Rect2 rect)
    {
        for (int i = 0; i < _placedCount; i++)
        {
            if (_placed[i].Intersects(rect)) return false;
        }

        if (_placedCount < _placed.Length) _placed[_placedCount++] = rect;
        return true;
    }

    /// <summary>
    /// Rótulo de una línea vertical (MC arriba, IC abajo): junto al borde del marco y, si ese sitio está ocupado por
    /// el de una línea vecina, una fila más adentro (hasta <see cref="MeridianRows"/>).
    /// </summary>
    private void MeridianLabel(Rect2 area, float x, bool top, string glyph, string angle, Color color)
    {
        if (x < area.Position.X || x + 3 + LabelWidth > area.End.X) return;
        for (int row = 0; row < MeridianRows; row++)
        {
            float y = top
                ? area.Position.Y + 2 + row * LabelHeight
                : area.End.Y - FontSizeBase - 4 - row * LabelHeight;
            var topLeft = new Vector2(x + 3, y);
            if (!TryPlace(new Rect2(topLeft, LabelWidth, LabelHeight))) continue;
            Label(topLeft, glyph, angle, color);
            return;
        }
    }

    /// <summary>
    /// Rótulo de una curva de horizonte: recorre sus puntos desde el más cercano al centro vertical del marco hacia
    /// los extremos y lo coloca en el primero que cae dentro del marco sin pisar otro rótulo.
    /// </summary>
    private void CurveLabel(Rect2 area, ReadOnlySpan<double> lat, ReadOnlySpan<double> lon, Vector2 offset, string glyph,
        string angle, Color color)
    {
        int n = Math.Min(lat.Length, lon.Length);
        if (n == 0) return;
        float middle = area.GetCenter().Y;
        int best = 0;
        float bestDistance = float.MaxValue;
        for (int k = 0; k < n; k++)
        {
            float distance = Math.Abs(_map.Y(lat[k]) - middle);
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = k;
        }

        int step = Math.Max(1, n / CurveCandidates);
        for (int d = 0; d < n; d += step)
        {
            for (int side = 0; side < 2; side++)
            {
                if (d == 0 && side == 1) continue;
                int k = side == 0 ? best + d : best - d;
                if (k < 0 || k >= n) continue;
                Vector2 topLeft = Point(lon[k], lat[k]) + offset;
                var rect = new Rect2(topLeft, LabelWidth, LabelHeight);
                if (!area.Encloses(rect) || !TryPlace(rect)) continue;
                Label(topLeft, glyph, angle, color);
                return;
            }
        }
    }

    private Vector2 Point(double longitude, double latitude) => new(_map.X(longitude), _map.Y(latitude));

    private void Label(Vector2 topLeft, string glyph, string angle, Color color)
    {
        DrawString(_font, new Vector2(topLeft.X, topLeft.Y + _ascent), glyph, HorizontalAlignment.Left, -1,
            FontSizeBase, color);
        DrawString(_font, new Vector2(topLeft.X + FontSizeBase + 2, topLeft.Y + _ascent), angle,
            HorizontalAlignment.Left, -1, FontSizeBase - 2, color);
    }

    private void Legend(Rect2 area, Color mc, Color ic, Color asc, Color dsc)
    {
        float y = area.End.Y + 4;
        float x = area.End.X - 300 - (ShowLocalSpace ? 50 : 0) - (ShowEclipse && _eclipsePath is not null ? 74 : 0);
        LegendItem(ref x, y, mc, 1.4f, "MC");
        LegendItem(ref x, y, ic, 1.0f, "IC");
        LegendItem(ref x, y, asc, 1.4f, "AC");
        LegendItem(ref x, y, dsc, 1.0f, "DC");
        if (ShowLocalSpace) LegendItem(ref x, y, InstrumentTheme.AspectDistinct(AspectType.Opposition), 1.0f, "EL");
        if (ShowEclipse && _eclipsePath is not null)
        {
            LegendItem(ref x, y, InstrumentTheme.TextStrong, 2.0f, "Eclipse");
            x += 24;
        }
        DrawString(_font, new Vector2(x + 4, y + _ascent), "geocéntricas", HorizontalAlignment.Left, -1,
            FontSizeBase - 1, InstrumentTheme.TextFaint);
    }

    private void LegendItem(ref float x, float y, Color color, float width, string text)
    {
        float mid = y + FontSizeBase / 2f + 1;
        DrawLine(new Vector2(x, mid), new Vector2(x + 18, mid), color, width);
        DrawString(_font, new Vector2(x + 22, y + _ascent), text, HorizontalAlignment.Left, -1, FontSizeBase - 1,
            InstrumentTheme.TextDim);
        x += 50;
    }
}
