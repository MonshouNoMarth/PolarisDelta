using System;
using System.IO;
using Microsoft.Data.Sqlite;
using PolarisDelta.Core.Storage;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Ficheros del usuario dañados o manipulados y permisos con los que se guardan (SECURITY.md).</summary>
public sealed class StorageSecurityTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "polaris-tests-" + Guid.NewGuid().ToString("N"));

    private string DbPath => Path.Combine(_directory, "PolarisDelta", UserDataPaths.ChartDatabaseFileName);

    private string SettingsPath => Path.Combine(_directory, "PolarisDelta", UserDataPaths.SettingsFileName);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
    }

    private static SettingsFile Parse(string text) => SettingsFile.Parse(new StringReader(text));

    [Fact]
    public void Settings_written_by_godot_config_file_are_read_and_round_trip()
    {
        SettingsFile s = Parse("[ui]\n\ntheme=\"Night\"\ncountry=\"FR\"\ncity_geoname_id=2988507\nchart_id=3\nfoundation=\"us-1776\"\n");
        Assert.Equal("Night", s.GetText("theme", "Dark"));
        Assert.Equal(2988507, s.GetInt32("city_geoname_id", 0));
        Assert.Equal(3, s.GetInteger("chart_id", 0));

        s.Save(SettingsPath);
        s = SettingsFile.Load(SettingsPath);
        Assert.Equal("FR", s.GetText("country", "ES"));
        Assert.Equal("us-1776", s.GetText("foundation", ""));
        Assert.Equal(3, s.GetInteger("chart_id", 0));
    }

    /// <summary>Con ConfigFile de Godot, este fichero ejecutaba el script al arrancar.</summary>
    [Fact]
    public void Settings_ignore_objects_and_anything_that_is_not_text_or_integer()
    {
        SettingsFile s = Parse(
            "[ui]\ntheme=Object(Node,\"script\":Object(GDScript,\"script/source\":\"extends Node\nfunc _init():\n" +
            "\tOS.execute(\\\"/bin/sh\\\",[])\n\"))\ncountry=Resource(\"res://x.gd\")\ncity_geoname_id=99999999999\n" +
            "foundation=\"a\\\"b\"\nchart_id=1.5\n[otra]\ncountry=\"FR\"\n");
        Assert.Equal("Dark", s.GetText("theme", "Dark"));
        Assert.Equal("ES", s.GetText("country", "ES"));
        Assert.Equal(7, s.GetInt32("city_geoname_id", 7));
        Assert.Equal("", s.GetText("foundation", ""));
        Assert.Equal(0, s.GetInteger("chart_id", 0));
        Assert.Throws<ArgumentException>(() => s.Set("theme", "x\"\nchart_id=1"));
    }

    [Fact]
    public void Oversized_settings_are_ignored()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, "[ui]\ntheme=\"Night\"\n" + new string('x', SettingsFile.MaxBytes));
        Assert.Equal("Dark", SettingsFile.Load(SettingsPath).GetText("theme", "Dark"));
    }

    [Theory]
    [InlineData("UPDATE natal_charts SET latitude = 5000")]
    [InlineData("UPDATE natal_charts SET latitude = 9e999")]
    [InlineData("UPDATE natal_charts SET geoname_id = 99999999999")]
    [InlineData("UPDATE natal_charts SET birth_local = 'ayer'")]
    [InlineData("UPDATE natal_charts SET name = hex(zeroblob(2000000))")]
    [InlineData("CREATE TRIGGER t AFTER INSERT ON natal_charts BEGIN DELETE FROM natal_charts; END")]
    [InlineData("ALTER TABLE natal_charts RENAME TO t; CREATE VIEW natal_charts AS WITH RECURSIVE c(x) AS " +
                "(SELECT 1 UNION ALL SELECT x FROM c) SELECT x AS id, 'a' AS name FROM c")]
    public void Tampered_database_is_reported_as_store_error(string sql)
    {
        CreateDatabase();
        using (var connection = new SqliteConnection("Data Source=" + DbPath + ";Pooling=False"))
        {
            connection.Open();
            using SqliteCommand cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        Assert.Throws<ChartStoreException>(() =>
        {
            using var store = new NatalChartStore(DbPath);
            store.LoadAll();
        });
    }

    [Fact]
    public void User_files_are_private_to_their_owner()
    {
        if (OperatingSystem.IsWindows()) return; // En Windows protege la carpeta del perfil.
        const UnixFileMode owner = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        CreateDatabase();
        new SettingsFile().Save(SettingsPath);
        Assert.Equal(owner | UnixFileMode.UserExecute, File.GetUnixFileMode(Path.GetDirectoryName(DbPath)!));
        Assert.Equal(owner, File.GetUnixFileMode(DbPath));
        Assert.Equal(owner, File.GetUnixFileMode(SettingsPath));

        // Una base de datos de una versión anterior (0644) se restringe al abrirla y conserva sus cartas.
        File.SetUnixFileMode(DbPath, owner | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        using var store = new NatalChartStore(DbPath);
        Assert.Single(store.LoadAll());
        Assert.Equal(owner, File.GetUnixFileMode(DbPath));
    }

    private void CreateDatabase()
    {
        using var store = new NatalChartStore(DbPath);
        store.Save(new SavedChart(0, "Prueba", new DateTime(1902, 3, 6, 21, 30, 0), "Europe/Madrid", "Madrid", "ES",
            40.4165, -3.70256, 667, 3117735));
    }
}
