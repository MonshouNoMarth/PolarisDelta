using System;
using System.IO;
using PolarisDelta.Core.Geo;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Contorno del mundo del repositorio (<c>data/geo/world.tsv.gz</c>) y formato del fichero.</summary>
public sealed class WorldOutlineTests
{
    [Fact]
    public void Loads_the_repository_outline()
    {
        string path = Path.Combine(GeoDirectory(), "world.tsv.gz");
        using FileStream stream = File.OpenRead(path);
        WorldOutline outline = WorldOutline.Load(stream);

        Assert.InRange(outline.LineCount, 1_500, 2_500);
        Assert.InRange(outline.PointCount, 60_000, 100_000);
        int coast = 0, borders = 0, points = 0;
        for (int i = 0; i < outline.LineCount; i++)
        {
            if (outline.KindOf(i) == OutlineKind.Coastline) coast++;
            else borders++;
            Assert.True(outline.Count(i) >= 2);
            Assert.Equal(outline.Count(i), outline.Longitudes(i).Length);
            Assert.Equal(outline.Count(i), outline.Latitudes(i).Length);
            points += outline.Count(i);
            foreach (double lat in outline.Latitudes(i)) Assert.InRange(lat, -90, 90);
        }

        Assert.Equal(outline.PointCount, points);
        Assert.True(coast > 1_000 && borders > 300, $"costas {coast}, fronteras {borders}");
    }

    [Fact]
    public void Parses_lines_and_rejects_malformed_input()
    {
        WorldOutline o = WorldOutline.Parse(new StringReader("C\t0.00,0.00 1.50,-2.25\n\nB\t-180.00,90.00 180.00,-90.00 0,0\n"));
        Assert.Equal(2, o.LineCount);
        Assert.Equal(OutlineKind.Coastline, o.KindOf(0));
        Assert.Equal(OutlineKind.Border, o.KindOf(1));
        Assert.Equal([0.0, 1.5], o.Longitudes(0).ToArray());
        Assert.Equal([0.0, -2.25], o.Latitudes(0).ToArray());
        Assert.Equal(3, o.Count(1));

        Assert.Throws<FormatException>(() => WorldOutline.Parse(new StringReader("X\t0,0 1,1\n")));
        Assert.Throws<FormatException>(() => WorldOutline.Parse(new StringReader("C\t0,0\n")));
        Assert.Throws<FormatException>(() => WorldOutline.Parse(new StringReader("C\t0,0 1;1\n")));
        Assert.Throws<FormatException>(() => WorldOutline.Parse(new StringReader("C\t0,0 200,1\n")));
    }

    private static string GeoDirectory()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "data", "geo");
            if (File.Exists(Path.Combine(candidate, "world.tsv.gz"))) return candidate;
        }

        throw new DirectoryNotFoundException("No se encontró data/geo/world.tsv.gz en el repositorio.");
    }
}
