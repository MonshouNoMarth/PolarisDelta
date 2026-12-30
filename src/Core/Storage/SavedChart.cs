using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Modules;

namespace PolarisDelta.Core.Storage;

/// <summary>
/// Carta natal guardada: nombre, hora civil local, zona IANA y lugar. Se guarda la hora de pared (no UTC) porque
/// es el dato de origen; la conversión a UTC se hace al calcular, con las reglas históricas de la zona.
/// </summary>
public readonly struct SavedChart
{
    public const int MaxNameLength = 120;

    public SavedChart(long id, string name, DateTime birthLocal, string timeZoneId, string placeName,
        string countryCode, double latitude, double longitude, double altitudeMeters, int geonameId,
        AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)
    {
        Id = id;
        Name = name;
        BirthLocal = DateTime.SpecifyKind(birthLocal, DateTimeKind.Unspecified);
        TimeZoneId = timeZoneId;
        PlaceName = placeName;
        CountryCode = countryCode;
        Latitude = latitude;
        Longitude = longitude;
        AltitudeMeters = altitudeMeters;
        GeonameId = geonameId;
        Ambiguity = ambiguity;
    }

    /// <summary>Clave en la base de datos; 0 si aún no se ha guardado.</summary>
    public long Id { get; }

    public string Name { get; }

    /// <summary>Fecha y hora civil del lugar de nacimiento (sin zona).</summary>
    public DateTime BirthLocal { get; }

    public string TimeZoneId { get; }

    /// <summary>Texto del lugar tal como se muestra («Madrid · España» o coordenadas manuales).</summary>
    public string PlaceName { get; }

    /// <summary>ISO alfa-2, vacío si el lugar se introdujo a mano.</summary>
    public string CountryCode { get; }

    public double Latitude { get; }

    public double Longitude { get; }

    public double AltitudeMeters { get; }

    /// <summary>Identificador GeoNames del lugar elegido en el catálogo; 0 si se introdujo a mano.</summary>
    public int GeonameId { get; }

    /// <summary>
    /// Elección del usuario para una hora que se repite al salir del horario de verano (estándar o verano);
    /// <see cref="AmbiguousTimePolicy.Reject"/> si no se eligió (la hora no es ambigua o falta la elección).
    /// </summary>
    public AmbiguousTimePolicy Ambiguity { get; }

    public SavedChart WithId(long id) => new(id, Name, BirthLocal, TimeZoneId, PlaceName, CountryCode, Latitude,
        Longitude, AltitudeMeters, GeonameId, Ambiguity);

    public BirthData ToBirthData() =>
        new(BirthLocal, TimeZoneId, new GeoLocation(Latitude, Longitude, AltitudeMeters), Ambiguity);

    /// <summary>
    /// Comprueba que la carta se puede calcular: nombre, coordenadas en rango, zona IANA existente y hora civil
    /// que exista en esa zona (una hora repetida al salir del horario de verano necesita <see cref="Ambiguity"/>: no se
    /// elige en silencio).
    /// </summary>
    /// <returns>Mensaje de error en español, o <c>null</c> si es válida.</returns>
    public string? Validate()
    {
        if (ValidateFields() is { } error) return error;
        try
        {
            CivilTime.ToUtc(BirthLocal, TimeZoneId, Longitude, Ambiguity);
        }
        catch (TimeZoneNotFoundException)
        {
            return $"La zona horaria «{TimeZoneId}» no existe (usa un identificador IANA, p. ej. Europe/Madrid).";
        }
        catch (ArgumentException ex)
        {
            return CivilTime.IsAmbiguous(BirthLocal, TimeZoneId)
                ? ex.Message + " Indica si era horario de verano o estándar."
                : ex.Message;
        }

        return null;
    }

    /// <summary>Solo los campos (nombre, coordenadas, fecha), sin consultar la zona horaria: los datos de zonas cambian de una
    /// versión a otra y no deben impedir leer una carta ya guardada.</summary>
    internal string? ValidateFields()
    {
        if (string.IsNullOrWhiteSpace(Name)) return "El nombre es obligatorio.";
        if (Name.Length > MaxNameLength) return $"El nombre admite como máximo {MaxNameLength} caracteres.";
        if (double.IsNaN(Latitude) || Latitude is < -90 or > 90) return "La latitud debe estar entre −90 y 90.";
        if (double.IsNaN(Longitude) || Longitude is < -180 or > 180) return "La longitud debe estar entre −180 y 180.";
        if (double.IsNaN(AltitudeMeters) || AltitudeMeters is < -500 or > 9000)
            return "La altitud debe estar entre −500 y 9000 m.";
        if (string.IsNullOrWhiteSpace(TimeZoneId)) return "Falta la zona horaria IANA.";
        if (BirthLocal.Year is < 1201 or > 2399) return "La fecha debe estar entre 1201 y 2399 (efemérides instaladas).";
        return null;
    }
}
