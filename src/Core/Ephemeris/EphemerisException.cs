using System;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>Error devuelto por Swiss Ephemeris (código de retorno negativo, fichero ausente, etc.).</summary>
public sealed class EphemerisException : Exception
{
    public EphemerisException(string message) : base(message)
    {
    }

    public EphemerisException(string message, Exception inner) : base(message, inner)
    {
    }
}
