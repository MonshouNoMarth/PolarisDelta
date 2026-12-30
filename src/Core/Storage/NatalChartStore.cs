using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using PolarisDelta.Core.Astro;
using SQLitePCL;

namespace PolarisDelta.Core.Storage;

/// <summary>
/// Cartas natales guardadas en SQLite (por defecto <see cref="UserDataPaths.ChartDatabasePath"/>,
/// <c>&lt;perfil&gt;/PolarisDelta/CNatales.db</c>).
/// </summary>
/// <remarks>
/// Mantiene una conexión abierta mientras vive la instancia. Usar desde un solo hilo (el de la interfaz) y solo
/// en acciones del usuario: cada operación asigna memoria. El esquema se versiona con <c>PRAGMA user_version</c>.
/// El fichero se trata como no fiable (el usuario puede traerlo de otro equipo): sin vistas ni disparadores, tamaño de
/// fila limitado y datos comprobados al leer. En macOS y Linux solo lo puede leer su dueño.
/// </remarks>
public sealed class NatalChartStore : IDisposable
{
    private const int SchemaVersion = 2;
    private const int MaxRowBytes = 1_000_000;
    private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss";

    private readonly SqliteConnection _connection;

    /// <param name="databasePath">Ruta del fichero; se crea (con su carpeta) si no existe.</param>
    /// <exception cref="ChartStoreException">El fichero no se puede abrir, no es una base de datos válida o es de una
    /// versión posterior de la aplicación.</exception>
    public NatalChartStore(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        DatabasePath = Path.GetFullPath(databasePath);
        string? directory = Path.GetDirectoryName(DatabasePath);
        try
        {
            if (!string.IsNullOrEmpty(directory)) PrivateFiles.CreateDirectory(directory);
            PrivateFiles.EnsureFile(DatabasePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ChartStoreException($"No se pudo crear {DatabasePath}: {ex.Message}", ex);
        }

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false,
        };
        _connection = new SqliteConnection(builder.ToString());
        try
        {
            _connection.Open();
            Harden();
            Migrate();
        }
        catch (SqliteException ex)
        {
            _connection.Dispose();
            throw new ChartStoreException($"No se pudo abrir {DatabasePath}: {ex.Message}", ex);
        }
        catch
        {
            _connection.Dispose();
            throw;
        }
    }

    public string DatabasePath { get; }

    /// <summary>Todas las cartas, por nombre (sin distinguir mayúsculas) e id.</summary>
    /// <exception cref="ChartStoreException">Error de lectura o fila corrupta.</exception>
    public List<SavedChart> LoadAll()
    {
        try
        {
            return ReadAll();
        }
        catch (SqliteException ex)
        {
            throw new ChartStoreException($"No se pudieron leer las cartas de {DatabasePath}: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidCastException or OverflowException
                                       or FormatException)
        {
            // Columna vacía, de otro tipo o fuera de rango: solo en un fichero dañado o manipulado.
            throw new ChartStoreException($"Hay datos no válidos en {DatabasePath}: {ex.Message}", ex);
        }
    }

    /// <summary>Guarda una carta nueva (o la actualiza si <see cref="SavedChart.Id"/> ≠ 0).</summary>
    /// <returns>La carta con su id.</returns>
    /// <exception cref="ArgumentException">La carta no es válida (<see cref="SavedChart.Validate"/>).</exception>
    /// <exception cref="KeyNotFoundException">Se pidió actualizar un id que no existe.</exception>
    /// <exception cref="ChartStoreException">Error de escritura (disco lleno, fichero bloqueado…).</exception>
    public SavedChart Save(SavedChart chart)
    {
        if (chart.Validate() is { } error) throw new ArgumentException(error, nameof(chart));
        try
        {
            return Write(chart);
        }
        catch (SqliteException ex)
        {
            throw new ChartStoreException($"No se pudo guardar la carta en {DatabasePath}: {ex.Message}", ex);
        }
    }

    /// <returns><c>true</c> si existía y se borró.</returns>
    /// <exception cref="ChartStoreException">Error de escritura.</exception>
    public bool Delete(long id)
    {
        try
        {
            using SqliteCommand cmd = _connection.CreateCommand();
            cmd.CommandText = "DELETE FROM natal_charts WHERE id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            return cmd.ExecuteNonQuery() > 0;
        }
        catch (SqliteException ex)
        {
            throw new ChartStoreException($"No se pudo borrar la carta en {DatabasePath}: {ex.Message}", ex);
        }
    }

    public void Dispose() => _connection.Dispose();

    private List<SavedChart> ReadAll()
    {
        using SqliteCommand cmd = _connection.CreateCommand();
        cmd.CommandText =
            "SELECT id, name, birth_local, time_zone, place_name, country_code, latitude, longitude, altitude_m, " +
            "geoname_id, dst_choice FROM natal_charts ORDER BY name COLLATE NOCASE, id";
        using SqliteDataReader reader = cmd.ExecuteReader();
        var charts = new List<SavedChart>();
        while (reader.Read())
        {
            string birth = reader.GetString(2);
            if (!DateTime.TryParseExact(birth, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out DateTime local))
                throw new ChartStoreException($"Fecha no válida en la carta {reader.GetInt64(0)}: «{birth}».");

            var chart = new SavedChart(reader.GetInt64(0), reader.GetString(1), local, reader.GetString(3),
                reader.GetString(4), reader.GetString(5), reader.GetDouble(6), reader.GetDouble(7),
                reader.GetDouble(8), reader.GetInt32(9), DstChoice(reader.GetInt32(10)));
            if (chart.ValidateFields() is { } error)
                throw new ChartStoreException($"Datos no válidos en la carta {chart.Id}: {error}");
            charts.Add(chart);
        }

        return charts;
    }

    private SavedChart Write(SavedChart chart)
    {
        using SqliteCommand cmd = _connection.CreateCommand();
        string now = DateTime.UtcNow.ToString(DateFormat, CultureInfo.InvariantCulture);
        if (chart.Id == 0)
        {
            cmd.CommandText =
                "INSERT INTO natal_charts (name, birth_local, time_zone, place_name, country_code, latitude, " +
                "longitude, altitude_m, geoname_id, dst_choice, created_utc, updated_utc) VALUES ($name, $birth, " +
                "$zone, $place, $country, $lat, $lon, $alt, $geo, $dst, $now, $now) RETURNING id";
        }
        else
        {
            cmd.CommandText =
                "UPDATE natal_charts SET name = $name, birth_local = $birth, time_zone = $zone, " +
                "place_name = $place, country_code = $country, latitude = $lat, longitude = $lon, " +
                "altitude_m = $alt, geoname_id = $geo, dst_choice = $dst, updated_utc = $now WHERE id = $id " +
                "RETURNING id";
            cmd.Parameters.AddWithValue("$id", chart.Id);
        }

        cmd.Parameters.AddWithValue("$name", chart.Name.Trim());
        cmd.Parameters.AddWithValue("$birth", chart.BirthLocal.ToString(DateFormat, CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$zone", chart.TimeZoneId.Trim());
        cmd.Parameters.AddWithValue("$place", chart.PlaceName.Trim());
        cmd.Parameters.AddWithValue("$country", chart.CountryCode);
        cmd.Parameters.AddWithValue("$lat", chart.Latitude);
        cmd.Parameters.AddWithValue("$lon", chart.Longitude);
        cmd.Parameters.AddWithValue("$alt", chart.AltitudeMeters);
        cmd.Parameters.AddWithValue("$geo", chart.GeonameId);
        cmd.Parameters.AddWithValue("$dst", (int)chart.Ambiguity);
        cmd.Parameters.AddWithValue("$now", now);

        object? id = cmd.ExecuteScalar();
        if (id is null) throw new KeyNotFoundException($"No existe la carta {chart.Id}.");
        return new SavedChart(Convert.ToInt64(id, CultureInfo.InvariantCulture), chart.Name.Trim(), chart.BirthLocal,
            chart.TimeZoneId.Trim(), chart.PlaceName.Trim(), chart.CountryCode, chart.Latitude, chart.Longitude,
            chart.AltitudeMeters, chart.GeonameId, chart.Ambiguity);
    }

    /// <summary>Columna <c>dst_choice</c>: 0 = sin elección, 1 = horario estándar, 2 = horario de verano.</summary>
    private static AmbiguousTimePolicy DstChoice(int value) => value switch
    {
        1 => AmbiguousTimePolicy.PreferStandardTime,
        2 => AmbiguousTimePolicy.PreferDaylightTime,
        _ => AmbiguousTimePolicy.Reject,
    };

    /// <summary>
    /// Defensas para un fichero ajeno. La aplicación solo crea una tabla: una vista o un disparador con otro contenido
    /// ejecutaría consultas arbitrarias (incluso sin fin) al leer o guardar, así que el fichero se rechaza.
    /// </summary>
    private void Harden()
    {
        raw.sqlite3_limit(_connection.Handle, raw.SQLITE_LIMIT_LENGTH, MaxRowBytes);
        using SqliteCommand cmd = _connection.CreateCommand();
        cmd.CommandText = "PRAGMA trusted_schema = OFF; PRAGMA cell_size_check = ON;";
        cmd.ExecuteNonQuery();
        cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type IN ('view', 'trigger')";
        if ((long)(cmd.ExecuteScalar() ?? 0L) > 0)
            throw new ChartStoreException($"{DatabasePath} contiene vistas o disparadores que PolarisDelta no crea; no se abre.");
    }

    private void Migrate()
    {
        long version;
        using (SqliteCommand get = _connection.CreateCommand())
        {
            get.CommandText = "PRAGMA user_version";
            version = (long)(get.ExecuteScalar() ?? 0L);
        }

        if (version > SchemaVersion)
            throw new ChartStoreException(
                $"{DatabasePath} es de una versión posterior de PolarisDelta (esquema {version}).");
        if (version == SchemaVersion) return;

        using SqliteTransaction tx = _connection.BeginTransaction();
        if (version < 1)
        {
            using SqliteCommand create = _connection.CreateCommand();
            create.Transaction = tx;
            create.CommandText =
                """
                CREATE TABLE IF NOT EXISTS natal_charts (
                    id           INTEGER PRIMARY KEY AUTOINCREMENT,
                    name         TEXT    NOT NULL,
                    birth_local  TEXT    NOT NULL,  -- hora civil local, ISO 8601 sin zona
                    time_zone    TEXT    NOT NULL,  -- identificador IANA
                    place_name   TEXT    NOT NULL,
                    country_code TEXT    NOT NULL DEFAULT '',
                    latitude     REAL    NOT NULL,  -- grados, norte positiva
                    longitude    REAL    NOT NULL,  -- grados, este positiva
                    altitude_m   REAL    NOT NULL DEFAULT 0,
                    geoname_id   INTEGER NOT NULL DEFAULT 0,
                    created_utc  TEXT    NOT NULL,
                    updated_utc  TEXT    NOT NULL
                );
                """;
            create.ExecuteNonQuery();
        }

        // Esquema 2: elección del usuario para horas repetidas al salir del horario de verano.
        using (SqliteCommand alter = _connection.CreateCommand())
        {
            alter.Transaction = tx;
            alter.CommandText =
                "ALTER TABLE natal_charts ADD COLUMN dst_choice INTEGER NOT NULL DEFAULT 0; PRAGMA user_version = 2;";
            alter.ExecuteNonQuery();
        }

        tx.Commit();
    }
}
