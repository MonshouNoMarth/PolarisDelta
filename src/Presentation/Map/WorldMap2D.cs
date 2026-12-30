using System;
using Godot;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Geo;
using PolarisDelta.Presentation.Text;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation.Map;

/// <summary>
/// Mapa del mundo vectorial en proyección equirectangular (longitud −180°…180°, latitud −90°…90°, relación 2:1):
/// retícula cada 30°, costas y fronteras de <see cref="WorldOutline"/> y el lugar elegido. Un clic informa de la
/// latitud y longitud pulsadas (<see cref="PlaceClicked"/>). Encima, <see cref="AstroMapOverlay2D"/> dibuja las
/// líneas de astrocartografía del instante y una barra permite elegir cuerpos y familias de líneas.
/// <para>Vista: la rueda del ratón amplía o reduce alrededor del puntero (×1 a ×32), arrastrar desplaza y un clic sin
/// arrastre elige el lugar; los botones «−», «+» y «1:1» hacen lo mismo desde la barra. Con más aumento el clic es más
/// fino (el radio de búsqueda de la ciudad va en píxeles) y la retícula pasa de 30° a 10° y 5°.</para>
/// </summary>
/// <remarks>
/// Las polilíneas se proyectan a <see cref="Vector2"/> al cambiar el tamaño (acción puntual) y se dibujan tal cual en
/// <see cref="_Draw"/>, que solo se repite al cambiar el lugar, el tamaño o el tema. Lo que cambia por frame (líneas y
/// coordenadas bajo el puntero) vive en la capa superpuesta, así que Godot no vuelve a grabar la capa base.
/// </remarks>
public partial class WorldMap2D : Control
{
    private const int FontSizeBase = 12;
    private const float Pad = 10;
    private const float TopReserve = 34;
    private const float BottomReserve = 22;
    private const double MaxZoom = 32;
    private const double ZoomStep = 1.25;
    private const float DragThreshold = 4;

    private Font _font = null!;
    private float _ascent;
    private WorldOutline? _outline;
    private Vector2[][] _projected = [];
    private Rect2 _area;
    private bool _hasPlace;
    private double _placeLatitude;
    private double _placeLongitude;
    private string _placeName = string.Empty;
    private AstroMapOverlay2D _overlay = null!;
    private Button _horizonButton = null!;
    private Button _meridianButton = null!;
    private Button _localSpaceButton = null!;
    private Button _resetViewButton = null!;
    private int _ownDraws;

    // Vista: aumento y centro geográfico del marco. Con aumento 1 el mapa entero ocupa el marco.
    private double _zoom = 1;
    private double _centerLongitude;
    private double _centerLatitude;
    private bool _pressed;
    private bool _dragging;
    private Vector2 _pressAt;
    private Vector2 _dragLast;

    /// <summary>Clic en el mapa: latitud y longitud geográficas (grados) y grados por píxel en ese momento.</summary>
    public event Action<double, double, double>? PlaceClicked;

    public int DrawCount => _ownDraws + (_overlay?.DrawCount ?? 0);

    /// <summary>Marco del mapa (relación 2:1) en coordenadas del control; con aumento, lo que sale de él se tapa.</summary>
    internal Rect2 Area => _area;

    /// <summary>Aumento de la vista (1 = mapa entero).</summary>
    public double Zoom => _zoom;

    /// <summary>
    /// Fija la vista: aumento (1–32) y centro geográfico, ajustado para que el mapa siga llenando el marco. Acción
    /// puntual: vuelve a proyectar las polilíneas.
    /// </summary>
    public void SetView(double zoom, double centerLatitude, double centerLongitude)
    {
        _zoom = Math.Clamp(zoom, 1, MaxZoom);
        double halfLon = 180 / _zoom;
        double halfLat = 90 / _zoom;
        _centerLongitude = Math.Clamp(centerLongitude, -180 + halfLon, 180 - halfLon);
        _centerLatitude = Math.Clamp(centerLatitude, -90 + halfLat, 90 - halfLat);
        if (_resetViewButton is not null) _resetViewButton.Disabled = _zoom == 1;
        Project();
        Redraw();
    }

    /// <summary>Amplía o reduce dejando fijo el punto geográfico que está bajo <paramref name="anchor"/>.</summary>
    private void ZoomAt(Vector2 anchor, double factor)
    {
        ToGeo(anchor, out double lat, out double lon);
        double zoom = Math.Clamp(_zoom * factor, 1, MaxZoom);
        // El punto (lat, lon) debe seguir en anchor: centro = punto − desplazamiento en píxeles a la nueva escala.
        double lonPerPixel = 360.0 / (_area.Size.X * zoom);
        double latPerPixel = 180.0 / (_area.Size.Y * zoom);
        Vector2 middle = _area.GetCenter();
        SetView(zoom, lat + (anchor.Y - middle.Y) * latPerPixel, lon - (anchor.X - middle.X) * lonPerPixel);
    }

    private void PanBy(Vector2 pixels)
    {
        if (_zoom == 1) return;
        SetView(_zoom, _centerLatitude + pixels.Y * 180.0 / (_area.Size.Y * _zoom),
            _centerLongitude - pixels.X * 360.0 / (_area.Size.X * _zoom));
    }

    public override void _Ready()
    {
        _font = InstrumentTheme.Mono;
        _ascent = _font.GetAscent(FontSizeBase);
        MouseFilter = MouseFilterEnum.Stop;
        ClipContents = true;
        MouseDefaultCursorShape = CursorShape.Cross;
        Resized += OnResized;

        _overlay = new AstroMapOverlay2D { MouseFilter = MouseFilterEnum.Ignore };
        _overlay.SetAnchorsPreset(LayoutPreset.FullRect);
        _overlay.Attach(this);
        AddChild(_overlay);
        MouseExited += () =>
        {
            _overlay.SetHover(false, 0, 0);
            _pressed = false;
            _dragging = false;
        };
        AddChild(BuildToolbar());
    }

    /// <summary>Líneas de astrocartografía a dibujar (null las oculta). Se leen en cada redibujado.</summary>
    public void SetLines(AstroMapLines? lines) => _overlay.SetLines(lines);

    /// <summary>Eclipse solar cuya trayectoria se dibuja (null lo quita). Acción puntual.</summary>
    public void SetEclipsePath(Core.Eclipses.EclipsePath? path, string label) => _overlay.SetEclipsePath(path, label);

    /// <summary>Muestra u oculta el Espacio Local (como su botón).</summary>
    public void ShowLocalSpace(bool on) => _localSpaceButton.ButtonPressed = on;

    /// <summary>Redibuja la capa base y la superpuesta (cambio de tema).</summary>
    public void Redraw()
    {
        QueueRedraw();
        _overlay.QueueRedraw();
    }

    /// <summary>
    /// Barra de líneas: un botón por cuerpo (Sol a Plutón), las familias AC/DC y MC/IC, Espacio Local y eclipse.
    /// </summary>
    private HBoxContainer BuildToolbar()
    {
        var bar = new HBoxContainer { Position = new Vector2(Pad, 2) };
        bar.AddThemeConstantOverride("separation", 2);
        bar.AddChild(new Label { Text = "Líneas", ThemeTypeVariation = "DimLabel" });
        bar.AddChild(new Control { CustomMinimumSize = new Vector2(4, 0) });
        foreach (CelestialBody body in CelestialBodies.Planets)
        {
            var button = new Button
            {
                Text = AstroText.BodyGlyph(body),
                TooltipText = AstroText.Body(body),
                ToggleMode = true,
                ButtonPressed = true,
                FocusMode = FocusModeEnum.None,
                CustomMinimumSize = new Vector2(28, 0),
            };
            CelestialBody captured = body;
            button.Toggled += on => _overlay.SetEnabled(captured, on);
            bar.AddChild(button);
        }

        bar.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
        _horizonButton = FamilyButton("AC/DC", "Ascendente y descendente: el cuerpo en el horizonte", on =>
        {
            _overlay.ShowHorizon = on;
            _overlay.QueueRedraw();
        });
        _meridianButton = FamilyButton("MC/IC", "Medio cielo y fondo del cielo: el cuerpo en el meridiano", on =>
        {
            _overlay.ShowMeridian = on;
            _overlay.QueueRedraw();
        });
        bar.AddChild(_horizonButton);
        bar.AddChild(_meridianButton);
        Button localSpace = _localSpaceButton = FamilyButton("EL", "Espacio Local: círculos máximos desde la ciudad hacia cada cuerpo", on =>
        {
            _overlay.ShowLocalSpace = on;
            _overlay.QueueRedraw();
        });
        localSpace.ButtonPressed = false;
        bar.AddChild(localSpace);
        bar.AddChild(FamilyButton("Eclipse", "Línea central del eclipse solar de ±15 días", on =>
        {
            _overlay.ShowEclipse = on;
            _overlay.QueueRedraw();
        }));
        bar.AddChild(new Control { CustomMinimumSize = new Vector2(8, 0) });
        bar.AddChild(ViewButton("−", "Reducir (rueda del ratón abajo)", () => ZoomAt(_area.GetCenter(), 1 / (ZoomStep * ZoomStep))));
        bar.AddChild(ViewButton("+", "Ampliar (rueda del ratón arriba); arrastra para desplazar", () => ZoomAt(_area.GetCenter(), ZoomStep * ZoomStep)));
        _resetViewButton = ViewButton("1:1", "Mapa entero", () => SetView(1, 0, 0));
        _resetViewButton.Disabled = true;
        bar.AddChild(_resetViewButton);
        return bar;
    }

    private static Button ViewButton(string text, string tooltip, Action pressed)
    {
        var button = new Button
        {
            Text = text,
            TooltipText = tooltip,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(28, 0),
        };
        button.Pressed += pressed;
        return button;
    }

    private static Button FamilyButton(string text, string tooltip, Action<bool> toggled)
    {
        var button = new Button
        {
            Text = text,
            TooltipText = tooltip,
            ToggleMode = true,
            ButtonPressed = true,
            FocusMode = FocusModeEnum.None,
        };
        button.Toggled += on => toggled(on);
        return button;
    }

    /// <summary>Contorno a dibujar (acción puntual: proyecta todas las polilíneas).</summary>
    public void SetOutline(WorldOutline outline)
    {
        _outline = outline;
        Project();
        QueueRedraw();
    }

    /// <summary>Lugar marcado en el mapa.</summary>
    public void SetPlace(double latitude, double longitude, string name)
    {
        _hasPlace = true;
        _placeLatitude = latitude;
        _placeLongitude = longitude;
        _placeName = name;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseMotion motion)
        {
            if (_pressed)
            {
                if (!_dragging && motion.Position.DistanceTo(_pressAt) > DragThreshold) _dragging = true;
                if (_dragging) PanBy(motion.Position - _dragLast);
                _dragLast = motion.Position;
            }

            bool inside = _area.HasPoint(motion.Position);
            double hoverLat = 0, hoverLon = 0;
            if (inside) ToGeo(motion.Position, out hoverLat, out hoverLon);
            _overlay.SetHover(inside, hoverLat, hoverLon);
            return;
        }

        if (@event is not InputEventMouseButton button) return;
        bool onMap = _area.HasPoint(button.Position);
        switch (button.ButtonIndex)
        {
            case MouseButton.WheelUp when button.Pressed && onMap:
                ZoomAt(button.Position, ZoomStep);
                AcceptEvent();
                break;
            case MouseButton.WheelDown when button.Pressed && onMap:
                ZoomAt(button.Position, 1 / ZoomStep);
                AcceptEvent();
                break;
            case MouseButton.Left when button.Pressed && onMap:
                _pressed = true;
                _dragging = false;
                _pressAt = button.Position;
                _dragLast = button.Position;
                AcceptEvent();
                break;
            case MouseButton.Left when !button.Pressed && _pressed:
                // Soltar sin haber arrastrado es un clic: elige el lugar. Tras un arrastre solo termina el desplazamiento.
                bool click = !_dragging && onMap;
                _pressed = false;
                _dragging = false;
                if (click)
                {
                    ToGeo(button.Position, out double lat, out double lon);
                    PlaceClicked?.Invoke(lat, lon, 360.0 / (_area.Size.X * _zoom));
                }

                AcceptEvent();
                break;
        }
    }

    public override void _Draw()
    {
        _ownDraws++;
        DrawRect(new Rect2(Vector2.Zero, Size), InstrumentTheme.Panel);
        DrawRect(_area, InstrumentTheme.Surface);

        // Retícula cada 30° (10° desde ×4 y 5° desde ×12); ecuador y meridiano de Greenwich más marcados.
        int step = _zoom >= 12 ? 5 : _zoom >= 4 ? 10 : 30;
        for (int lon = -180; lon <= 180; lon += step)
        {
            float x = X(lon);
            if (x < _area.Position.X || x > _area.End.X) continue;
            DrawLine(new Vector2(x, _area.Position.Y), new Vector2(x, _area.End.Y),
                lon == 0 ? InstrumentTheme.Border : InstrumentTheme.Grid, 1);
        }

        for (int lat = -90; lat <= 90; lat += step)
        {
            float y = Y(lat);
            if (y < _area.Position.Y || y > _area.End.Y) continue;
            DrawLine(new Vector2(_area.Position.X, y), new Vector2(_area.End.X, y),
                lat == 0 ? InstrumentTheme.Border : InstrumentTheme.Grid, 1);
        }

        if (_outline is not null)
        {
            Color coast = InstrumentTheme.TextDim;
            Color border = InstrumentTheme.TextFaint;
            border.A *= 0.7f;
            for (int i = 0; i < _projected.Length; i++)
            {
                bool isCoast = _outline.KindOf(i) == OutlineKind.Coastline;
                DrawPolyline(_projected[i], isCoast ? coast : border, isCoast ? 1.1f : 0.8f, true);
            }
        }

        if (_hasPlace)
        {
            var p = new Vector2(X(_placeLongitude), Y(_placeLatitude));
            Color c = InstrumentTheme.Warm;
            DrawLine(p - new Vector2(9, 0), p + new Vector2(9, 0), c, 1.5f);
            DrawLine(p - new Vector2(0, 9), p + new Vector2(0, 9), c, 1.5f);
            DrawArc(p, 4, 0, MathF.Tau, 16, c, 1.5f, true);
            DrawString(_font, new Vector2(p.X + 8, p.Y - 6), _placeName, HorizontalAlignment.Left, -1, FontSizeBase, c);
        }

        DrawFrameMask(this, _area, Size);
        DrawRect(_area, InstrumentTheme.Border, false, 1);
    }

    /// <summary>
    /// Tapa con el color del panel lo dibujado fuera del marco (con aumento, costas y líneas lo desbordan). Lo usan la
    /// capa base y la superpuesta; la barra de botones es un nodo hijo posterior y queda encima. Sin asignaciones.
    /// </summary>
    internal static void DrawFrameMask(CanvasItem canvas, Rect2 area, Vector2 size)
    {
        Color panel = InstrumentTheme.Panel;
        canvas.DrawRect(new Rect2(0, 0, size.X, area.Position.Y), panel);
        canvas.DrawRect(new Rect2(0, area.End.Y, size.X, Math.Max(size.Y - area.End.Y, 0)), panel);
        canvas.DrawRect(new Rect2(0, area.Position.Y, area.Position.X, area.Size.Y), panel);
        canvas.DrawRect(new Rect2(area.End.X, area.Position.Y, Math.Max(size.X - area.End.X, 0), area.Size.Y), panel);
    }

    private void OnResized()
    {
        Project();
        QueueRedraw();
    }

    /// <summary>Rectángulo 2:1 centrado y polilíneas proyectadas (acción puntual).</summary>
    private void Project()
    {
        float width = Math.Max(Size.X - 2 * Pad, 2);
        float height = Math.Max(Size.Y - TopReserve - BottomReserve, 1);
        if (width > 2 * height) width = 2 * height;
        else height = width / 2;
        float top = TopReserve + (Size.Y - TopReserve - BottomReserve - height) / 2;
        _area = new Rect2((Size.X - width) / 2, top, width, height);
        if (_outline is null) return;

        if (_projected.Length != _outline.LineCount) _projected = new Vector2[_outline.LineCount][];
        for (int i = 0; i < _outline.LineCount; i++)
        {
            ReadOnlySpan<double> lon = _outline.Longitudes(i);
            ReadOnlySpan<double> lat = _outline.Latitudes(i);
            Vector2[] points = _projected[i] ?? new Vector2[lon.Length];
            for (int k = 0; k < lon.Length; k++)
                points[k] = new Vector2(X(lon[k]), Y(lat[k]));
            _projected[i] = points;
        }
    }

    internal float X(double longitude) =>
        _area.Position.X + _area.Size.X * (float)(0.5 + (longitude - _centerLongitude) / 360 * _zoom);

    internal float Y(double latitude) =>
        _area.Position.Y + _area.Size.Y * (float)(0.5 - (latitude - _centerLatitude) / 180 * _zoom);

    private void ToGeo(Vector2 p, out double latitude, out double longitude)
    {
        longitude = Math.Clamp(_centerLongitude + ((p.X - _area.Position.X) / _area.Size.X - 0.5) * 360.0 / _zoom, -180, 180);
        latitude = Math.Clamp(_centerLatitude - ((p.Y - _area.Position.Y) / _area.Size.Y - 0.5) * 180.0 / _zoom, -90, 90);
    }
}
