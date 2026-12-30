using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Los ficheros binarios del repositorio (efemérides, catálogos y fuentes) no se pueden revisar leyendo un PR: aquí se
/// comprueba que son los de <c>SHA256SUMS</c> y que no falta ninguno en esa lista.
/// </summary>
public sealed class BundledFilesTests
{
    [Fact]
    public void Binary_files_match_their_recorded_sha256()
    {
        string root = RepositoryRoot();
        var expected = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(Path.Combine(root, "SHA256SUMS")))
            if (line.Length > 66) expected.Add(line[66..], line[..64]);

        var actual = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach ((string folder, string pattern) in new[] { ("ephe", "*.se1"), ("data", "*.gz"), ("fonts", "*.ttf") })
        {
            foreach (string path in Directory.GetFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories))
            {
                using FileStream stream = File.OpenRead(path);
                actual.Add(Path.GetRelativePath(root, path).Replace('\\', '/'),
                    Convert.ToHexStringLower(SHA256.HashData(stream)));
            }
        }

        Assert.Equal(expected, actual);
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "SHA256SUMS"))) directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("No se encuentra SHA256SUMS.");
    }
}
