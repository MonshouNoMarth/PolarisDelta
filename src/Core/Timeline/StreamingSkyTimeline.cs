using System;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Doble búfer de <see cref="SkyTimeline"/>: mientras el tiempo avanza dentro de la ventana activa, un hilo de
/// fondo precalcula la siguiente y se intercambian sin bloquear. Así el bucle por frame nunca llama a Swiss
/// Ephemeris ni asigna memoria (las asignaciones de SwissEphNet ocurren en el hilo de fondo).
/// </summary>
/// <remarks>
/// <see cref="TryEvaluate"/> debe llamarse siempre desde el mismo hilo (el principal). El hilo de fondo solo
/// toca el búfer de reserva, y únicamente entre la petición y la señal de terminado.
/// </remarks>
public sealed class StreamingSkyTimeline : IDisposable
{
    private const int Idle = 0;
    private const int Building = 1;
    private const int Ready = 2;

    /// <summary>Espera tras el primer fallo del precálculo; se duplica en cada fallo seguido hasta <see cref="MaxRetryDelayMs"/>.</summary>
    public const int FirstRetryDelayMs = 250;

    public const int MaxRetryDelayMs = 8000;

    private readonly AutoResetEvent _wake = new(false);
    private readonly Thread _worker;

    private SkyTimeline _active;
    private SkyTimeline _standby;
    private int _state = Idle;
    private double _requestedCenter;
    private volatile bool _disposed;
    private volatile string? _lastError;
    private int _consecutiveFailures;
    private long _retryAtMs;

    public StreamingSkyTimeline(EphemerisService ephemeris, SkyTimelineOptions options)
    {
        _active = new SkyTimeline(ephemeris, options);
        _standby = new SkyTimeline(ephemeris, options);
        _worker = new Thread(WorkerLoop) { IsBackground = true, Name = "SkyTimeline prefetch" };
        _worker.Start();
    }

    public SkyTimelineOptions Options => _active.Options;

    /// <summary>Ventana activa (para consultar <see cref="SkyTimeline.Unavailable"/>, límites, etc.).</summary>
    public SkyTimeline Active => _active;

    /// <summary>Último error del hilo de fondo, si lo hubo (se borra al precalcular con éxito).</summary>
    public string? LastError => _lastError;

    /// <summary>
    /// Precálculos fallidos seguidos. Tras cada fallo no se reintenta hasta pasados 250 ms, 500 ms, 1 s… (máx. 8 s):
    /// un error persistente (p. ej. fuera de las efemérides) no relanza el cálculo en cada frame.
    /// </summary>
    public int ConsecutiveFailures => Volatile.Read(ref _consecutiveFailures);

    /// <summary>True mientras se precalcula una ventana en segundo plano.</summary>
    public bool IsPrefetching => Volatile.Read(ref _state) == Building;

    /// <summary>
    /// Construye la ventana activa centrada en <paramref name="centerJd"/> de forma síncrona (acción puntual del
    /// usuario: saltar a una fecha, cambiar de módulo). No espera a un precálculo en curso.
    /// </summary>
    public void BuildNow(double centerJd) => BuildNow(centerJd, 0);

    /// <summary>
    /// Como <see cref="BuildNow(double)"/>, pero si <paramref name="quickHalfSpanDays"/> es positiva y menor que la
    /// semiamplitud completa, solo esa ventana corta se construye de forma síncrona y la completa se pide al hilo de
    /// fondo, que la entrega a <see cref="TryEvaluate"/> al terminar. Reduce la espera del hilo principal al cambiar
    /// de módulo o de lugar (p. ej. Ciudad: de ~0,6 s a decenas de ms).
    /// </summary>
    public void BuildNow(double centerJd, double quickHalfSpanDays)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        // Un precálculo en curso no se espera (bloqueaba el hilo principal hasta ~0,6 s): el hilo de fondo solo
        // escribe en la ventana de reserva y esta llamada solo en la activa. Si ya había una reserva lista, se
        // descarta; si aún se está calculando, TryEvaluate decidirá al recibirla si cubre mejor el instante.
        Interlocked.CompareExchange(ref _state, Idle, Ready);
        bool quick = quickHalfSpanDays > 0 && quickHalfSpanDays < _active.Options.HalfSpanDays;
        if (quick) _active.Build(centerJd, quickHalfSpanDays);
        else _active.Build(centerJd);
        // Acción del usuario con éxito: se reintenta enseguida si hace falta.
        Volatile.Write(ref _consecutiveFailures, 0);
        Volatile.Write(ref _retryAtMs, 0);
        _lastError = null;
        if (quick) RequestPrefetch(centerJd);
    }

    /// <summary>
    /// Evalúa el instante en la ventana activa; si se acerca al borde, pide la siguiente en segundo plano y la
    /// adopta cuando está lista. Devuelve false si el instante aún no está cubierto (el llamador conserva el
    /// frame anterior). Sin asignaciones.
    /// </summary>
    public bool TryEvaluate(double jd, ZodiacMode mode, ChartFrame frame, ChartFrame? natal = null)
    {
        if (Volatile.Read(ref _state) == Ready)
        {
            // Se adopta la ventana nueva si cubre el instante con más margen hasta sus bordes que la activa (también
            // cuando ambas tienen el mismo centro y la nueva es la completa que sustituye a una corta).
            if (_standby.Covers(jd) && (!_active.Covers(jd) || Margin(_standby, jd) > Margin(_active, jd)))
            {
                (_active, _standby) = (_standby, _active);
            }

            Volatile.Write(ref _state, Idle);
        }

        // Semiamplitud real de la ventana activa (puede ser una corta de BuildNow).
        double half = _active.IsBuilt ? (_active.EndJd - _active.StartJd) * 0.5 : _active.Options.HalfSpanDays;
        double fullHalf = _active.Options.HalfSpanDays;
        bool covered = _active.Covers(jd);
        if (covered && half < fullHalf * 0.999)
        {
            // Ventana corta de BuildNow: se pide la completa centrada en el instante (también si la petición hecha
            // al construirla no pudo salir porque el hilo de fondo estaba ocupado).
            RequestPrefetch(jd);
        }
        else if (!covered || Math.Abs(jd - _active.CenterJd) > half * 0.5)
        {
            // Centro adelantado en la dirección del movimiento para que la nueva ventana dure más.
            double direction = jd >= _active.CenterJd ? 1 : -1;
            RequestPrefetch(covered ? jd + direction * fullHalf * 0.5 : jd);
        }

        return covered && _active.TryEvaluate(jd, mode, frame, natal);
    }

    /// <summary>
    /// Detiene el hilo de fondo sin esperarlo: si está a mitad de un precálculo termina por su cuenta y libera sus
    /// recursos al salir (esperar bloqueaba el hilo principal hasta ~0,6 s al cambiar de módulo durante un precálculo).
    /// </summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _wake.Set();
    }

    private static double Margin(SkyTimeline window, double jd) => Math.Min(jd - window.StartJd, window.EndJd - jd);

    private void RequestPrefetch(double center)
    {
        if (_disposed || Volatile.Read(ref _state) != Idle) return;
        if (Environment.TickCount64 < Volatile.Read(ref _retryAtMs)) return;
        _requestedCenter = center;
        Volatile.Write(ref _state, Building);
        _wake.Set();
    }

    private void WorkerLoop()
    {
        while (true)
        {
            _wake.WaitOne();
            if (_disposed)
            {
                _wake.Dispose();
                return;
            }

            if (Volatile.Read(ref _state) != Building) continue;
            try
            {
                _standby.Build(_requestedCenter);
                _lastError = null;
                Volatile.Write(ref _consecutiveFailures, 0);
                Volatile.Write(ref _retryAtMs, 0);
                Volatile.Write(ref _state, Ready);
            }
            catch (Exception ex)
            {
                // Cualquier excepción no capturada en un hilo de fondo termina el proceso: se registra y la
                // ventana activa sigue en uso (el llamador conserva el último frame).
                _lastError = ex.Message;
                int failures = Interlocked.Increment(ref _consecutiveFailures);
                long delay = Math.Min((long)FirstRetryDelayMs << Math.Min(failures - 1, 16), MaxRetryDelayMs);
                Volatile.Write(ref _retryAtMs, Environment.TickCount64 + delay);
                Volatile.Write(ref _state, Idle);
            }
        }
    }
}
