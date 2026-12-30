using System;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Presentation.Text;

namespace PolarisDelta.Presentation.Eclipses;

/// <summary>Textos de la vista de eclipses (cadenas estáticas o escritas en un buffer: se dibujan sin asignar).</summary>
internal static class EclipseText
{
    public static string Type(EclipseType type) => type switch
    {
        EclipseType.Total => "Total",
        EclipseType.Annular => "Anular",
        EclipseType.Hybrid => "Híbrido",
        EclipseType.Partial => "Parcial",
        _ => "Penumbral",
    };

    /// <summary>«64.7S 087.1E»: latitud y longitud geográficas con un decimal (~10 km; el detalle da dos).</summary>
    public static int WritePlace(double latitude, double longitude, Span<char> destination)
    {
        int n = CharFormat.WriteFixed(Math.Abs(latitude), 1, 2, false, destination);
        destination[n++] = latitude < 0 ? 'S' : 'N';
        destination[n++] = ' ';
        n += CharFormat.WriteFixed(Math.Abs(longitude), 1, 3, false, destination[n..]);
        destination[n++] = longitude < 0 ? 'W' : 'E';
        return n;
    }
}
