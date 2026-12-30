using System;
using Godot;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Presentation;

/// <summary>
/// Verificación Zero-GC dentro de Godot (<c>-- --verify-gc</c>): recorre los módulos reproduciendo y arrastrando
/// el tiempo y mide con <see cref="GC.GetAllocatedBytesForCurrentThread"/> los bytes asignados en el hilo
/// principal entre frames consecutivos (incluye <c>_Process</c>, los <c>_Draw</c> y las señales). Los primeros
/// frames de cada tramo, donde se simula la acción del usuario que lo configura, no se miden.
/// </summary>
internal sealed class GcVerifier
{
    private const int Warmup = 12;

    private static readonly string[] Names =
    [
        "Mundial · tropical · 7 días/s",
        "Mundial · sideral · 7 días/s",
        "Mundial · arrastre del deslizador",
        "País · 1 día/s",
        "Ciudad (topocéntrico) · 1 día/s",
        "Tránsitos · 7 días/s",
        "Tránsitos · sideral · 30 días/s",
        "Tránsitos · Ciclos · 7 días/s",
        "Mundial · Ciclos · 7 días/s",
        "Mundial · Eclipses · 7 días/s",
        "Ciudad · Mapa, EL y eclipse · 1 h/s",
        "País · fundación · Ciclos · 7 días/s",
        "Natal",
        "Revolución solar · sobre natal",
        "Revolución lunar · sobre natal",
        "Progresiones · 30 días/s",
        "Tránsitos · Estrellas · 7 días/s",
        "Natal · Estrellas (cálculo de fondo)",
    ];

    private static readonly int[] Frames = [240, 180, 240, 240, 300, 240, 300, 300, 300, 300, 240, 300, 60, 60, 60, 300, 300, 120];

    private readonly long[] _maxBytes = new long[Names.Length];
    private readonly long[] _totalBytes = new long[Names.Length];
    private readonly int[] _measured = new int[Names.Length];
    private readonly int[] _stalls = new int[Names.Length];
    private readonly int[] _draws = new int[Names.Length];
    private readonly int[] _backdropDraws = new int[Names.Length];
    private readonly double[] _setupMilliseconds = new double[Names.Length];
    private readonly double[] _wheelMicroseconds = new double[Names.Length];
    private readonly double[] _tableMicroseconds = new double[Names.Length];

    private MainView _view = null!;
    private int _segment;
    private int _frameInSegment;
    private long _lastBytes;
    private bool _measurePrevious;
    private bool _finished;
    private int _drawsAtSegmentStart;
    private int _backdropAtSegmentStart;
    private double _wheelAtSegmentStart;
    private double _tableAtSegmentStart;
    private bool _starsRecomputed;

    public void Start(MainView view)
    {
        _view = view;
        _lastBytes = GC.GetAllocatedBytesForCurrentThread();
    }

    public void BeginFrame()
    {
        if (_finished) return;
        long now = GC.GetAllocatedBytesForCurrentThread();
        if (_measurePrevious)
        {
            long delta = now - _lastBytes;
            _totalBytes[_segment] += delta;
            _measured[_segment]++;
            if (delta > _maxBytes[_segment]) _maxBytes[_segment] = delta;
        }

        if (_frameInSegment >= Frames[_segment])
        {
            _draws[_segment] = _view.DrawCount - _drawsAtSegmentStart;
            _backdropDraws[_segment] = _view.VerifyBackdropDraws - _backdropAtSegmentStart;
            _wheelMicroseconds[_segment] = _view.VerifyWheelMicroseconds - _wheelAtSegmentStart;
            _tableMicroseconds[_segment] = _view.VerifyTableMicroseconds - _tableAtSegmentStart;
            if (_segment == Names.Length - 1) _starsRecomputed = _view.VerifyStarsAtShownInstant();
            _segment++;
            _frameInSegment = 0;
            if (_segment == Names.Length)
            {
                Finish();
                return;
            }
        }

        if (_frameInSegment == 0)
        {
            _drawsAtSegmentStart = _view.DrawCount;
            _backdropAtSegmentStart = _view.VerifyBackdropDraws;
            _wheelAtSegmentStart = _view.VerifyWheelMicroseconds;
            _tableAtSegmentStart = _view.VerifyTableMicroseconds;
            // Tiempo que la acción del usuario simulada (cambio de módulo, vista o zodiaco) ocupa el hilo principal.
            long started = System.Diagnostics.Stopwatch.GetTimestamp();
            Setup(_segment);
            _setupMilliseconds[_segment] = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        }

        if (_segment == 2)
            _view.VerifyScrub(25.0 * Math.Sin(_frameInSegment * 0.05));

        _measurePrevious = _frameInSegment >= Warmup;
        _frameInSegment++;
        _lastBytes = GC.GetAllocatedBytesForCurrentThread();
        // Lo asignado por Setup/VerifyScrub de este frame queda fuera: se mide desde aquí. El arrastre del
        // deslizador sí se cuenta porque su efecto (evaluación y dibujo) ocurre durante el resto del frame.
    }

    public void CountStall()
    {
        if (!_finished) _stalls[_segment]++;
    }

    public void EndFrame()
    {
    }

    private void Setup(int segment)
    {
        switch (segment)
        {
            case 0:
                _view.VerifySetModule(AppModule.World);
                _view.VerifySetZodiac(ZodiacMode.Tropical);
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 1:
                _view.VerifySetZodiac(ZodiacMode.Sidereal);
                break;
            case 2:
                _view.VerifySetZodiac(ZodiacMode.Tropical);
                _view.VerifyPause();
                break;
            case 3:
                _view.VerifySetModule(AppModule.Country);
                _view.VerifyPlay(MainView.SpeedDay);
                break;
            case 4:
                _view.VerifySetModule(AppModule.City);
                _view.VerifyPlay(MainView.SpeedDay);
                break;
            case 5:
                _view.VerifySetModule(AppModule.Transits);
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 6:
                _view.VerifySetZodiac(ZodiacMode.Sidereal);
                _view.VerifyPlay(MainView.SpeedMonth);
                break;
            case 7:
                // Vista Ciclos con resultados (búsqueda síncrona en el frame de preparación, no medido): el cursor
                // del mapa y la marca del evento siguiente se mueven con el tiempo.
                _view.VerifySetZodiac(ZodiacMode.Tropical);
                _view.VerifyCycles(transitPairs: true);
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 8:
                // Ciclos de Mundial (conjunciones mayores): misma mecánica con la rueda simple.
                _view.VerifySetModule(AppModule.World);
                _view.VerifyCycles(transitPairs: true);
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 9:
                // Eclipses de Mundial: tabla con resultados y marca del eclipse siguiente moviéndose.
                _view.VerifyEclipses();
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 10:
                // Mapa de Ciudad: rueda, líneas de astrocartografía, Espacio Local y sombra del eclipse se mueven con el
                // tiempo (la capa base no).
                _view.VerifyMap();
                _view.VerifyPlay(MainView.SpeedHour);
                break;
            case 11:
                // País con carta fundacional (EE. UU. 1776): bi-rueda y vista Ciclos con resultados.
                _view.VerifyFoundation("us-1776");
                _view.VerifySetModule(AppModule.Country);
                _view.VerifyCycles(transitPairs: false);
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 12:
                _view.VerifySetModule(AppModule.Natal);
                break;
            case 13:
                // Carta fija calculada en el frame de preparación: bi-rueda con la natal dentro.
                _view.VerifySolarReturn(2026, overNatal: true);
                break;
            case 14:
                // La otra carta fija del módulo: la revolución lunar en curso, también sobre la natal.
                _view.VerifyLunarReturn(overNatal: true);
                break;
            case 15:
                // Cielo del día progresado sobre la natal, con AC y MC por arco solar recalculados en cada frame.
                _view.VerifySetModule(AppModule.Progressions);
                _view.VerifyPlay(MainView.SpeedMonth);
                break;
            case 16:
                // Lista completa de estrellas (posiciones calculadas en el frame de preparación) con las conjunciones de
                // tránsitos y natal recalculadas en cada frame mientras el tiempo corre.
                _view.VerifySetModule(AppModule.Transits);
                _view.VerifyStars();
                _view.VerifyPlay(MainView.SpeedWeek);
                break;
            case 17:
                // Natal con la vista Estrellas: el instante cambia al de la natal, la lista lo pide al hilo de fondo tras
                // quedarse quieto y recoge el resultado (petición y recogida medidas).
                _view.VerifySetModule(AppModule.Natal);
                break;
        }
    }

    private void Finish()
    {
        _finished = true;
        bool ok = true;
        GD.Print("── Verificación Zero-GC (bytes asignados en el hilo principal por frame) ──");
        for (int i = 0; i < Names.Length; i++)
        {
            ok &= _maxBytes[i] == 0 && _draws[i] > 0;
            GD.Print($"{Names[i],-36} frames medidos {_measured[i],4}  máx {_maxBytes[i],6} B  total {_totalBytes[i],8} B  " +
                     $"redibujados {_draws[i],4}  fondo {_backdropDraws[i],3}  frames en espera {_stalls[i],3}  " +
                     $"preparación {_setupMilliseconds[i],4:0} ms  dibujo µs/frame: rueda {_wheelMicroseconds[i] / Frames[i],5:0}  tabla {_tableMicroseconds[i] / Frames[i],5:0}");
        }

        // El último tramo debe haber pedido y recogido del hilo de fondo las posiciones en el instante de la natal.
        GD.Print("Estrellas recalculadas en segundo plano al instante de la natal: " + (_starsRecomputed ? "sí" : "no"));
        ok &= _starsRecomputed;
        GD.Print(ok ? "RESULTADO: 0 B por frame en todos los tramos." : "RESULTADO: hay asignaciones por frame.");
        _view.GetTree().Quit(ok ? 0 : 1);
    }
}
