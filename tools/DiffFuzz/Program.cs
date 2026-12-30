using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.DiffFuzz;

/// <summary>
/// Pruebas diferenciales con entradas aleatorias. Argumentos: oráculo, carpeta ephe de la aplicación, carpeta ephe del
/// oráculo, semilla y factor de escala. Sale con código 1 si hay algún fallo.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string oracle = args[0], ephe = args[1], oracleEphe = args[2];
        int seed = args.Length > 3 ? int.Parse(args[3]) : 1;
        double scale = args.Length > 4 ? double.Parse(args[4]) : 1;
        string[]? only = args.Length > 5 ? args[5].Split(',') : null;
        var clock = Stopwatch.StartNew();
        var report = new Report();
        using var service = new EphemerisService(ephe);
        var domains = new Domains(service, new Random(seed), report, ephe);
        List<Case> cases = domains.Generate(scale, only);

        // Orden aleatorio sobre un único servicio, como en la aplicación: destapa estado global heredado entre llamadas
        // (modo sideral, observador, fichero de efemérides).
        var order = new Random(seed ^ 0x5eed);
        for (int i = cases.Count - 1; i > 0; i--)
        {
            int j = order.Next(i + 1);
            (cases[i], cases[j]) = (cases[j], cases[i]);
        }

        // En tandas de 64, primero las de un bloque de efemérides y luego las del otro: reabrir los ficheros en cada consulta
        // multiplicaría el tiempo por diez sin probar nada más.
        cases = cases.Chunk(64).SelectMany((c, k) => c.OrderBy(x => x.Early == (k % 2 == 0))).ToList();
        foreach (Case c in cases) Run(c);
        Console.Error.WriteLine($"aplicación: {cases.Count} casos, {clock.Elapsed.TotalSeconds:F1} s");
        double[]?[] answers = Oracle.Ask(oracle, oracleEphe, cases.Select(c => c.Query).ToArray());
        Console.Error.WriteLine($"oráculo: {clock.Elapsed.TotalSeconds:F1} s");
        for (int i = 0; i < cases.Count; i++) Compare(cases[i], answers[i], report);
        if (Environment.GetEnvironmentVariable("DIFFFUZZ_EXPORT") is { Length: > 0 } export) Export(export, cases, answers);

        if (only is null || only.Contains("concurrencia")) Concurrency(cases, report);
        if (only is null || only.Contains("zonas horarias"))
            Zones.Run(Environment.GetEnvironmentVariable("DIFFFUZZ_ZONES") ?? "zones.py", new Random(seed), (int)(20000 * scale), report);
        if (only is null || only.Contains("robustez")) Robustness.Run(ephe, new Random(seed), (int)(20000 * scale), report);
        report.Print(Console.Out, 12);
        Console.WriteLine($"\nSemilla {seed}, escala {scale}: {cases.Count} consultas al oráculo, {report.FailureCount} fallos, " +
                          $"{clock.Elapsed.TotalSeconds:F0} s");
        return report.FailureCount == 0 ? 0 : 1;
    }

    /// <summary>Guarda las consultas y las respuestas del oráculo para los tests de xUnit (DifferentialReferenceTests).</summary>
    private static void Export(string path, List<Case> cases, double[]?[] answers)
    {
        using var writer = new StreamWriter(path) { NewLine = "\n" };
        writer.WriteLine("# Casos aleatorios y respuestas de Swiss Ephemeris C 2.10.03. Generado con tools/DiffFuzz/export.sh.");
        for (int i = 0; i < cases.Count; i++)
            writer.WriteLine(cases[i].Query + "|" + (answers[i] is { } a ? string.Join(' ', a.Select(v => v.ToString("0.#########"))) : "err"));
    }

    private static void Run(Case c)
    {
        if (c.App is null) return;
        try
        {
            c.Actual = c.App();
        }
        catch (EphemerisException)
        {
            c.Actual = null; // Error declarado: el oráculo debe darlo también.
        }
        catch (Exception ex)
        {
            c.Crash = ex;
        }
    }

    private static void Compare(Case c, double[]? expected, Report report)
    {
        report.Count(c.Domain);
        string context = $"{c.Label} [{c.Query}]";
        if (c.Crash is not null)
        {
            report.Fail(c.Domain, $"excepción {c.Crash.GetType().Name}: {c.Crash.Message}  {context}");
            return;
        }

        if (c.Check is not null)
        {
            if (c.Check(expected) is string problem) report.Fail(c.Domain, problem + "  " + context);
            return;
        }

        if (expected is null || c.Actual is null)
        {
            if ((expected is null) != (c.Actual is null))
                report.Fail(c.Domain, $"solo {(expected is null ? "el oráculo" : "la aplicación")} da error  {context}");
            return;
        }

        for (int i = 0; i < c.Metrics.Length; i++)
        {
            Metric m = c.Metrics[i];
            double d = c.Actual[i] - expected[i];
            if (m.Circular) d = AngleMath.Normalize180(d);
            report.Measure(c.Domain, m, Math.Abs(d) * m.Scale, context);
        }
    }

    /// <summary>Las mismas consultas desde cuatro hilos a la vez deben dar lo mismo que en serie.</summary>
    private static void Concurrency(List<Case> cases, Report report)
    {
        Case[] subset = cases.Where(c => c.App is not null && c.Actual is not null && c.Metrics.Length > 0).Take(8000).ToArray();
        var results = new double[]?[subset.Length];
        Parallel.For(0, 4, w =>
        {
            for (int i = w; i < subset.Length; i += 4)
            {
                try
                {
                    results[i] = subset[i].App!();
                }
                catch (Exception ex)
                {
                    lock (report) report.Fail("concurrencia", $"{ex.GetType().Name}: {ex.Message}  {subset[i].Label} [{subset[i].Query}]");
                }
            }
        });
        for (int i = 0; i < subset.Length; i++)
        {
            report.Count("concurrencia");
            if (results[i] is null) continue;
            for (int k = 0; k < subset[i].Metrics.Length; k++)
                report.Measure("concurrencia", new Metric("4 hilos frente a 1", 0.1),
                    Math.Abs(AngleMath.Normalize180(results[i]![k] - subset[i].Actual![k])) * 3600, subset[i].Query);
        }
    }
}
