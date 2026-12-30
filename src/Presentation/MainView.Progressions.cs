using System;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Progressions;

namespace PolarisDelta.Presentation;

/// <summary>
/// Módulo «Progresiones»: bi-rueda con la natal dentro y, fuera, el cielo del día progresado (un día de efemérides por
/// año de vida) con su ascendente y medio cielo por arco solar. El tiempo corre como en Tránsitos: el bucle por frame
/// evalúa el precálculo en el día progresado y no llama a Swiss Ephemeris.
/// </summary>
public partial class MainView
{
    private SecondaryProgressions? _progressions;

    private bool ProgressionsShown => _module == AppModule.Progressions && _progressions is not null;

    /// <summary>Instante en que se evalúa el cielo: el día progresado en Progresiones y el mostrado en el resto.</summary>
    private double SkyJd() => ProgressionsShown ? _progressions!.ProgressedJulianDay(_jd) : _jd;

    /// <summary>Prepara las progresiones de <see cref="_natal"/> (ya calculada). Acción del usuario: puede asignar.</summary>
    /// <returns>El mensaje de error, o <c>null</c>.</returns>
    private string? PrepareProgressions()
    {
        _progressions = null;
        if (EphemerisHost.Calculator is not ChartCalculator calculator || _natal is null)
            return "Swiss Ephemeris no está inicializado.";
        try
        {
            _progressions = new PersonalModule(calculator).Progressions(_natal);
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or EphemerisException)
        {
            return "Progresiones: " + ex.Message;
        }
    }
}
