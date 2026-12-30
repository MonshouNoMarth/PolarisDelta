using System;
using System.Threading;
using System.Threading.Tasks;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Cycles;

/// <summary>
/// Ejecuta <see cref="CycleSearch"/> en un hilo de fondo. El hilo principal solo lee <see cref="State"/> y
/// <see cref="Progress"/> (sin asignaciones) y recoge <see cref="Result"/> cuando el estado es
/// <see cref="CycleSearchState.Completed"/>.
/// </summary>
public sealed class CycleSearchJob : IDisposable
{
    private readonly CycleSearch _search;
    private CancellationTokenSource? _cancellation;
    private int _state;
    private long _progressBits;
    private int _generation;

    public CycleSearchJob(EphemerisService ephemeris)
    {
        _search = new CycleSearch(ephemeris);
    }

    public CycleSearchState State => (CycleSearchState)Volatile.Read(ref _state);

    /// <summary>Fracción completada de la búsqueda en curso [0, 1].</summary>
    public double Progress => BitConverter.Int64BitsToDouble(Interlocked.Read(ref _progressBits));

    /// <summary>Resultado de la última búsqueda completada.</summary>
    public CycleSearchResult? Result { get; private set; }

    /// <summary>Mensaje de la última búsqueda fallida.</summary>
    public string? Error { get; private set; }

    /// <summary>Lanza una búsqueda; cancela la anterior si seguía en curso. Asigna: solo en acciones del usuario.</summary>
    public void Start(CycleQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        Cancel();
        var cts = new CancellationTokenSource();
        _cancellation = cts;
        int generation = Interlocked.Increment(ref _generation);
        Result = null;
        Error = null;
        SetProgress(0);
        Volatile.Write(ref _state, (int)CycleSearchState.Running);
        Task.Run(() => Execute(query, cts.Token, generation));
    }

    public void Cancel()
    {
        CancellationTokenSource? cts = Interlocked.Exchange(ref _cancellation, null);
        if (cts is null) return;
        cts.Cancel();
        if (State == CycleSearchState.Running) Volatile.Write(ref _state, (int)CycleSearchState.Cancelled);
    }

    public void Dispose() => Cancel();

    private void Execute(CycleQuery query, CancellationToken token, int generation)
    {
        try
        {
            CycleSearchResult result = _search.Run(query, token, p =>
            {
                if (Volatile.Read(ref _generation) == generation) SetProgress(p);
            });
            Finish(generation, CycleSearchState.Completed, result, null);
        }
        catch (OperationCanceledException)
        {
            Finish(generation, CycleSearchState.Cancelled, null, null);
        }
        catch (Exception ex) when (ex is EphemerisException or ArgumentException or ObjectDisposedException)
        {
            Finish(generation, CycleSearchState.Failed, null, ex.Message);
        }
        catch (Exception ex)
        {
            // Un fallo inesperado no debe terminar el proceso desde un hilo de fondo.
            Finish(generation, CycleSearchState.Failed, null, ex.GetType().Name + ": " + ex.Message);
        }
    }

    private void Finish(int generation, CycleSearchState state, CycleSearchResult? result, string? error)
    {
        if (Volatile.Read(ref _generation) != generation) return; // superada por otra búsqueda
        Result = result;
        Error = error;
        Volatile.Write(ref _state, (int)state);
    }

    private void SetProgress(double value) => Interlocked.Exchange(ref _progressBits, BitConverter.DoubleToInt64Bits(value));
}
