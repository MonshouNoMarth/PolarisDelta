using System.Diagnostics;

namespace PolarisDelta.Presentation.Text;

/// <summary>
/// Cronómetro acumulado del tiempo de <c>_Draw</c> de un control (emisión de primitivas en el hilo principal), para la
/// verificación por línea de comandos. Sin asignaciones.
/// </summary>
public struct DrawTimer
{
    private long _ticks;
    private long _started;

    /// <summary>Número de dibujos medidos.</summary>
    public int Count { get; private set; }

    /// <summary>Tiempo total acumulado, en microsegundos.</summary>
    public readonly double TotalMicroseconds => _ticks * 1e6 / Stopwatch.Frequency;

    public void Begin() => _started = Stopwatch.GetTimestamp();

    public void End()
    {
        _ticks += Stopwatch.GetTimestamp() - _started;
        Count++;
    }
}
