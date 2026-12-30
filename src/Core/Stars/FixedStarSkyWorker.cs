using System;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Stars;

/// <summary>
/// Hilo de fondo que calcula <see cref="FixedStarSky"/> a petición. <see cref="Request"/> y <see cref="TryTake"/> no
/// asignan: se pueden llamar desde el bucle por frame. Una petición nueva sustituye a la pendiente; si llega mientras
/// se calcula otra, el resultado anterior se descarta y se calcula la nueva.
/// </summary>
public sealed class FixedStarSkyWorker : IDisposable
{
    private readonly EphemerisService _ephemeris;
    private readonly FixedStarCatalog _catalog;
    private readonly Thread _thread;
    private readonly AutoResetEvent _wake = new(false);
    private readonly Lock _gate = new();

    // Protegidos por _gate.
    private int _requestVersion;
    private int _computedVersion;
    private double _requestJd;
    private ZodiacSettings _requestZodiac;
    private FixedStarSky? _ready;
    private string? _error;
    private bool _busy;
    private bool _disposed;

    public FixedStarSkyWorker(EphemerisService ephemeris, FixedStarCatalog catalog)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _thread = new Thread(Run) { IsBackground = true, Name = "PolarisDelta.FixedStarSky" };
        _thread.Start();
    }

    public FixedStarCatalog Catalog => _catalog;

    /// <summary>True mientras hay una petición pendiente o en cálculo.</summary>
    public bool IsBusy
    {
        get
        {
            lock (_gate) return _busy || _requestVersion != _computedVersion;
        }
    }

    /// <summary>Error de la última consulta (la cadena se conserva hasta la siguiente con éxito); null si no hubo.</summary>
    public string? LastError
    {
        get
        {
            lock (_gate) return _error;
        }
    }

    /// <summary>Pide las posiciones en <paramref name="julianDayUt"/> y <paramref name="zodiac"/>. Sin asignaciones.</summary>
    public void Request(double julianDayUt, ZodiacSettings zodiac)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _requestJd = julianDayUt;
            _requestZodiac = zodiac;
            _requestVersion++;
        }

        _wake.Set();
    }

    /// <summary>Recoge el último resultado terminado (una sola vez). Sin asignaciones.</summary>
    public bool TryTake(out FixedStarSky sky)
    {
        lock (_gate)
        {
            if (_ready is null)
            {
                sky = null!;
                return false;
            }

            sky = _ready;
            _ready = null;
            return true;
        }
    }

    /// <summary>Calcula en el hilo que llama (capturas y pruebas). Asigna.</summary>
    public FixedStarSky ComputeNow(double julianDayUt, ZodiacSettings zodiac) =>
        FixedStarSky.Compute(_ephemeris, _catalog, julianDayUt, zodiac);

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
        }

        _wake.Set();
        _thread.Join();
        _wake.Dispose();
    }

    private void Run()
    {
        while (true)
        {
            _wake.WaitOne();
            while (true)
            {
                int version;
                double jd;
                ZodiacSettings zodiac;
                lock (_gate)
                {
                    if (_disposed) return;
                    if (_requestVersion == _computedVersion) break;
                    version = _requestVersion;
                    jd = _requestJd;
                    zodiac = _requestZodiac;
                    _busy = true;
                }

                FixedStarSky? sky = null;
                string? error = null;
                try
                {
                    sky = FixedStarSky.Compute(_ephemeris, _catalog, jd, zodiac);
                }
                catch (Exception ex) when (ex is EphemerisException or ArgumentException or ObjectDisposedException)
                {
                    error = "Estrellas fijas: " + ex.Message;
                }

                lock (_gate)
                {
                    _busy = false;
                    _computedVersion = version;
                    // Si llegó otra petición mientras se calculaba, se descarta este resultado y se repite el bucle.
                    if (version != _requestVersion) continue;
                    if (sky is not null)
                    {
                        _ready = sky;
                        _error = null;
                    }
                    else
                    {
                        _error = error;
                    }
                }
            }
        }
    }
}
