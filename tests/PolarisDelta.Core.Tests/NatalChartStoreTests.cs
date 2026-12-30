using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Storage;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class NatalChartStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "polaris-tests-" + Guid.NewGuid().ToString("N"));

    private string DbPath => Path.Combine(_directory, "sub", UserDataPaths.ChartDatabaseFileName);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }

    private static SavedChart Sample(string name = "Prueba", long id = 0) =>
        new(id, name, new DateTime(1902, 3, 6, 21, 30, 0), "Europe/Madrid", "Madrid · España", "ES", 40.4165,
            -3.70256, 667, 3117735);

    [Fact]
    public void Creates_folder_and_round_trips_all_fields()
    {
        using (var store = new NatalChartStore(DbPath))
        {
            SavedChart saved = store.Save(Sample("  Ana  "));
            Assert.True(saved.Id > 0);
            Assert.Equal("Ana", saved.Name);
        }

        Assert.True(File.Exists(DbPath));
        using var reopened = new NatalChartStore(DbPath);
        List<SavedChart> all = reopened.LoadAll();
        SavedChart c = Assert.Single(all);
        Assert.Equal("Ana", c.Name);
        Assert.Equal(new DateTime(1902, 3, 6, 21, 30, 0), c.BirthLocal);
        Assert.Equal(DateTimeKind.Unspecified, c.BirthLocal.Kind);
        Assert.Equal("Europe/Madrid", c.TimeZoneId);
        Assert.Equal("Madrid · España", c.PlaceName);
        Assert.Equal("ES", c.CountryCode);
        Assert.Equal(40.4165, c.Latitude); // REAL de SQLite = double: sin pérdida
        Assert.Equal(-3.70256, c.Longitude);
        Assert.Equal(667, c.AltitudeMeters);
        Assert.Equal(3117735, c.GeonameId);
    }

    [Fact]
    public void Update_delete_and_order_by_name()
    {
        using var store = new NatalChartStore(DbPath);
        SavedChart b = store.Save(Sample("beta"));
        store.Save(Sample("Alfa"));
        SavedChart edited = store.Save(new SavedChart(b.Id, "Beta", new DateTime(2000, 1, 1, 12, 0, 0),
            "America/New_York", "New York City · Estados Unidos", "US", 40.71427, -74.00597, 10, 5128581));
        Assert.Equal(b.Id, edited.Id);

        List<SavedChart> all = store.LoadAll();
        Assert.Equal(["Alfa", "Beta"], [all[0].Name, all[1].Name]);
        Assert.Equal("America/New_York", all[1].TimeZoneId);

        Assert.True(store.Delete(b.Id));
        Assert.False(store.Delete(b.Id));
        Assert.Single(store.LoadAll());
        Assert.Throws<KeyNotFoundException>(() => store.Save(Sample("x", id: 9999)));
    }

    /// <summary>Hora repetida al salir del horario de verano (Madrid, 2023-10-29 02:30): sin elección es un error;
    /// la elección se guarda (esquema 2) y decide el instante.</summary>
    [Fact]
    public void Ambiguous_time_needs_a_choice_that_is_stored()
    {
        var local = new DateTime(2023, 10, 29, 2, 30, 0);
        SavedChart Make(AmbiguousTimePolicy p) => new(0, "Ambigua", local, "Europe/Madrid", "Madrid · España", "ES",
            40.4165, -3.70256, 667, 3117735, p);

        Assert.True(CivilTime.IsAmbiguous(local, "Europe/Madrid"));
        Assert.False(CivilTime.IsAmbiguous(local, "LMT"));
        Assert.False(CivilTime.IsAmbiguous(local.AddHours(2), "Europe/Madrid"));
        Assert.Contains("verano o estándar", Make(AmbiguousTimePolicy.Reject).Validate());
        Assert.Null(Make(AmbiguousTimePolicy.PreferDaylightTime).Validate());

        using var store = new NatalChartStore(DbPath);
        long summer = store.Save(Make(AmbiguousTimePolicy.PreferDaylightTime)).Id;
        long winter = store.Save(Make(AmbiguousTimePolicy.PreferStandardTime)).Id;
        List<SavedChart> all = store.LoadAll();
        SavedChart s = all.Find(c => c.Id == summer);
        SavedChart w = all.Find(c => c.Id == winter);
        Assert.Equal(AmbiguousTimePolicy.PreferDaylightTime, s.Ambiguity);
        Assert.Equal(AmbiguousTimePolicy.PreferStandardTime, w.Ambiguity);
        Assert.Equal(new DateTime(2023, 10, 29, 0, 30, 0, DateTimeKind.Utc), s.ToBirthData().ToUtc()); // CEST, UTC+2
        Assert.Equal(new DateTime(2023, 10, 29, 1, 30, 0, DateTimeKind.Utc), w.ToBirthData().ToUtc()); // CET, UTC+1
    }

    [Fact]
    public void Schema_1_database_is_migrated_keeping_its_charts()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(DbPath)!);
        using (var connection = new SqliteConnection("Data Source=" + DbPath))
        {
            connection.Open();
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText =
                """
                CREATE TABLE natal_charts (
                    id INTEGER PRIMARY KEY AUTOINCREMENT, name TEXT NOT NULL, birth_local TEXT NOT NULL,
                    time_zone TEXT NOT NULL, place_name TEXT NOT NULL, country_code TEXT NOT NULL DEFAULT '',
                    latitude REAL NOT NULL, longitude REAL NOT NULL, altitude_m REAL NOT NULL DEFAULT 0,
                    geoname_id INTEGER NOT NULL DEFAULT 0, created_utc TEXT NOT NULL, updated_utc TEXT NOT NULL);
                INSERT INTO natal_charts (name, birth_local, time_zone, place_name, latitude, longitude, created_utc,
                    updated_utc) VALUES ('Antigua', '1902-03-06T21:30:00', 'Europe/Madrid', 'Madrid', 40.4165, -3.70256,
                    '2026-01-01T00:00:00', '2026-01-01T00:00:00');
                PRAGMA user_version = 1;
                """;
            cmd.ExecuteNonQuery();
        }

        SqliteConnection.ClearAllPools();
        using var store = new NatalChartStore(DbPath);
        SavedChart c = Assert.Single(store.LoadAll());
        Assert.Equal("Antigua", c.Name);
        Assert.Equal(AmbiguousTimePolicy.Reject, c.Ambiguity);
    }

    [Fact]
    public void Birth_data_converts_with_historical_rules()
    {
        // 1902: Madrid usaba hora media de Greenwich (UTC+0) hasta 1918, no UTC+1.
        DateTime utc = Sample().ToBirthData().ToUtc();
        Assert.Equal(new DateTime(1902, 3, 6, 21, 30, 0, DateTimeKind.Utc), utc);
    }

    [Theory]
    [InlineData("", "Europe/Madrid", 40, 2026, 6, 1, 12, "nombre")]
    [InlineData("A", "Europa/Madrid", 40, 2026, 6, 1, 12, "zona")]
    [InlineData("A", "Europe/Madrid", 95, 2026, 6, 1, 12, "latitud")]
    [InlineData("A", "Europe/Madrid", 40, 1100, 6, 1, 12, "1201")]
    [InlineData("A", "Europe/Madrid", 40, 2026, 3, 29, 2, "no existe")]
    public void Validation_rejects_bad_input(string name, string zone, double lat, int y, int m, int d, int h,
        string expected)
    {
        var chart = new SavedChart(0, name, new DateTime(y, m, d, h, 30, 0), zone, "x", "", lat, 0, 0, 0);
        string? error = chart.Validate();
        Assert.NotNull(error);
        Assert.Contains(expected, error, StringComparison.OrdinalIgnoreCase);
        using var store = new NatalChartStore(DbPath);
        Assert.Throws<ArgumentException>(() => store.Save(chart));
    }

    [Fact]
    public void Rejects_newer_schema()
    {
        using (var store = new NatalChartStore(DbPath)) store.Save(Sample());
        using (var raw = new SqliteConnection("Data Source=" + DbPath + ";Pooling=False"))
        {
            raw.Open();
            using SqliteCommand cmd = raw.CreateCommand();
            cmd.CommandText = "PRAGMA user_version = 99";
            cmd.ExecuteNonQuery();
        }

        Assert.Throws<ChartStoreException>(() => new NatalChartStore(DbPath));
    }

    [Fact]
    public void User_folder_is_profile_plus_polarisdelta()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.Equal(Path.Combine(home, "PolarisDelta", "CNatales.db"), UserDataPaths.ChartDatabasePath);
    }
}
