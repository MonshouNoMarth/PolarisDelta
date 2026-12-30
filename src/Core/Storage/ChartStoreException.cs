using System;

namespace PolarisDelta.Core.Storage;

/// <summary>Error de la base de datos de cartas (fichero ilegible, bloqueado, de otra versión…).</summary>
public sealed class ChartStoreException : Exception
{
    public ChartStoreException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
