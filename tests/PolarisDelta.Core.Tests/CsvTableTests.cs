using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using PolarisDelta.Core.Export;
using Xunit;

namespace PolarisDelta.Core.Tests;

public sealed class CsvTableTests
{
    [Fact]
    public void Writes_rfc4180_with_invariant_round_trip_numbers_under_any_culture()
    {
        CultureInfo previous = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("es-ES"); // coma decimal
        try
        {
            var table = new CsvTable("cuerpo", "longitud", "nota");
            double longitude = 345.39101234567891;
            table.AddRow("Sol", CsvTable.Number(longitude), "Regulus,alLeo");
            table.AddRow("Luna", CsvTable.Number(double.NaN), "dice \"hola\"\nfin");
            table.AddRow("Marte", CsvTable.Number(-0.5, 3), CsvTable.Number(12L));

            string text = table.ToString();
            Assert.Equal(
                "cuerpo,longitud,nota\r\n" +
                "Sol,345.3910123456789,\"Regulus,alLeo\"\r\n" +
                "Luna,,\"dice \"\"hola\"\"\nfin\"\r\n" +
                "Marte,-0.500,12\r\n", text);
            Assert.Equal(longitude, double.Parse("345.3910123456789", CultureInfo.InvariantCulture));
            Assert.Equal(3, table.RowCount);
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Rejects_rows_of_the_wrong_width_and_saves_utf8_with_bom()
    {
        var table = new CsvTable("a", "b");
        Assert.Throws<ArgumentException>(() => table.AddRow("solo uno"));
        table.AddRow("Júpiter ♃", "x");

        string path = Path.Combine(Path.GetTempPath(), "polaris-csv-" + Guid.NewGuid().ToString("N") + ".csv");
        try
        {
            table.Save(path);
            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
            Assert.Equal("a,b\r\nJúpiter ♃,x\r\n", Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
