#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using System.Globalization;
using System.Text.Json;

const string nodeResultsFileName = "nodejs-benchmark-results.json";
const string dotnetResultsFileName = "dotnet-benchmark-results.json";

var nodeResultsPath = FindResultsFile(nodeResultsFileName);
var dotnetResultsPath = FindResultsFile(dotnetResultsFileName);

if (nodeResultsPath is null)
{
    PrintMissingFileMessage("Node.js", nodeResultsFileName);
    return;
}

if (dotnetResultsPath is null)
{
    PrintMissingFileMessage(".NET", dotnetResultsFileName);
    return;
}

var nodeSummary = await LoadBenchmarkSummary(nodeResultsPath).ConfigureAwait(false);
var dotnetSummary = await LoadBenchmarkSummary(dotnetResultsPath).ConfigureAwait(false);

if (nodeSummary is null || dotnetSummary is null)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("❌ No fue posible leer los archivos de resultados.");
    Console.ResetColor();
    Environment.Exit(1);
}

WriteHeader("Comparativa de Rendimiento: Node.js vs .NET");
Console.WriteLine($"\nFecha de pruebas Node.js: {nodeSummary.Timestamp}");
Console.WriteLine($"Fecha de pruebas .NET: {dotnetSummary.Timestamp}\n");

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Comparación de pruebas individuales ===");
Console.ResetColor();

var allTestNames = nodeSummary.Tests.Select(t => t.TestName)
    .Union(dotnetSummary.Tests.Select(t => t.TestName))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
    .ToList();

foreach (var testName in allTestNames)
{
    var nodeTest = nodeSummary.Tests.FirstOrDefault(t => string.Equals(t.TestName, testName, StringComparison.OrdinalIgnoreCase));
    var dotnetTest = dotnetSummary.Tests.FirstOrDefault(t => string.Equals(t.TestName, testName, StringComparison.OrdinalIgnoreCase));

    if (nodeTest is null || dotnetTest is null)
    {
        continue;
    }

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"\n{testName}:");
    Console.ResetColor();

    PrintComparisonTable(new[]
    {
        ComparisonRow.Text("Implementación", nodeTest.TestName ?? "Node.js", dotnetTest.TestName ?? ".NET"),
        ComparisonRow.Numeric("Solicitudes/segundo", nodeTest.Rps, dotnetTest.Rps, higherIsBetter: true),
        ComparisonRow.Numeric("Tiempo de respuesta (ms)", nodeTest.AvgResponseTime, dotnetTest.AvgResponseTime, higherIsBetter: false),
        ComparisonRow.Numeric("Tasa de éxito (%)", nodeTest.SuccessRate, dotnetTest.SuccessRate, higherIsBetter: true),
        ComparisonRow.Numeric("HTTP 200", nodeTest.SuccessRequests, dotnetTest.SuccessRequests, higherIsBetter: true),
        ComparisonRow.Numeric("HTTP 409", nodeTest.ConflictRequests, dotnetTest.ConflictRequests, higherIsBetter: false),
        ComparisonRow.Numeric("HTTP errores", nodeTest.ErrorRequests, dotnetTest.ErrorRequests, higherIsBetter: false),
        ComparisonRow.Numeric("CPU API máx. (%)", nodeTest.MaxApiCpu, dotnetTest.MaxApiCpu, higherIsBetter: false),
        ComparisonRow.Numeric("Memoria API máx. (%)", nodeTest.MaxApiMem, dotnetTest.MaxApiMem, higherIsBetter: false)
    });
}

Console.ForegroundColor = ConsoleColor.Magenta;
Console.WriteLine("\n=== Límites del sistema ===");
Console.ResetColor();

PrintComparisonTable(new[]
{
    ComparisonRow.Numeric("Máx. RPS sostenido", nodeSummary.MaxRps, dotnetSummary.MaxRps, higherIsBetter: true),
    ComparisonRow.Numeric("Máx. usuarios concurrentes", nodeSummary.MaxUsers, dotnetSummary.MaxUsers, higherIsBetter: true),
    ComparisonRow.Numeric("Tiempo de respuesta promedio (ms)", nodeSummary.AvgResponseTime, dotnetSummary.AvgResponseTime, higherIsBetter: false)
});

WriteHeader("Conclusión Final");

var netBetterInRps = dotnetSummary.MaxRps > nodeSummary.MaxRps;
var netBetterInResponseTime = dotnetSummary.AvgResponseTime < nodeSummary.AvgResponseTime;
var netBetterInUsers = dotnetSummary.MaxUsers >= nodeSummary.MaxUsers;

var netAdvantageCount = 0;
if (netBetterInRps)
{
    netAdvantageCount++;
}
if (netBetterInResponseTime)
{
    netAdvantageCount++;
}
if (netBetterInUsers)
{
    netAdvantageCount++;
}

var winner = netAdvantageCount >= 2 ? ".NET" : "Node.js";

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine($"\n🏆 En términos generales, {winner} muestra un mejor rendimiento:");
Console.ResetColor();

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n✅ Ventajas de .NET:");
Console.ResetColor();

if (netBetterInRps)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • {FormatPercentageChange(dotnetSummary.MaxRps, nodeSummary.MaxRps)} más solicitudes por segundo ({dotnetSummary.MaxRps:F2} vs {nodeSummary.MaxRps:F2})"));
    Console.ResetColor();
}
if (netBetterInResponseTime)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • {FormatPercentageChange(nodeSummary.AvgResponseTime, dotnetSummary.AvgResponseTime)} mejor tiempo de respuesta ({dotnetSummary.AvgResponseTime:F2} ms vs {nodeSummary.AvgResponseTime:F2} ms)"));
    Console.ResetColor();
}
if (netBetterInUsers)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • Soporta más usuarios concurrentes ({dotnetSummary.MaxUsers:F0} vs {nodeSummary.MaxUsers:F0})"));
    Console.ResetColor();
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n✅ Ventajas de Node.js:");
Console.ResetColor();

if (!netBetterInRps)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • {FormatPercentageChange(nodeSummary.MaxRps, dotnetSummary.MaxRps)} más solicitudes por segundo ({nodeSummary.MaxRps:F2} vs {dotnetSummary.MaxRps:F2})"));
    Console.ResetColor();
}
if (!netBetterInResponseTime)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • {FormatPercentageChange(dotnetSummary.AvgResponseTime, nodeSummary.AvgResponseTime)} mejor tiempo de respuesta ({nodeSummary.AvgResponseTime:F2} ms vs {dotnetSummary.AvgResponseTime:F2} ms)"));
    Console.ResetColor();
}
if (!netBetterInUsers)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine(FormattableString.Invariant($"  • Soporta más usuarios concurrentes ({nodeSummary.MaxUsers:F0} vs {dotnetSummary.MaxUsers:F0})"));
    Console.ResetColor();
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n📊 Resumen:");
Console.ResetColor();
Console.WriteLine($"  • .NET ganó en {netAdvantageCount} de 3 métricas clave");
Console.WriteLine($"  • Node.js ganó en {3 - netAdvantageCount} de 3 métricas clave");

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("\n🔍 RECOMENDACIÓN:");
Console.ResetColor();
Console.WriteLine(winner == ".NET"
    ? "  Basado en las pruebas de rendimiento, la implementación de .NET es recomendada para este caso de uso."
    : "  Basado en las pruebas de rendimiento, la implementación de Node.js es recomendada para este caso de uso.");

Console.ForegroundColor = ConsoleColor.DarkYellow;
Console.WriteLine("\n⚠️ NOTA: Esta comparación está basada solo en métricas de rendimiento. Considera también otros factores como:");
Console.WriteLine("  • Facilidad de mantenimiento");
Console.WriteLine("  • Disponibilidad de desarrolladores");
Console.WriteLine("  • Integración con otros sistemas");
Console.WriteLine("  • Requisitos específicos del proyecto");
Console.ResetColor();

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n🎯 Análisis comparativo completado.");
Console.ResetColor();

static string? FindResultsFile(string fileName)
{
    var candidateFolders = new[]
    {
        Environment.CurrentDirectory,
        Path.Combine(Environment.CurrentDirectory, "scripts"),
        Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..")),
        Path.Combine(Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "..")), "scripts")
    };

    foreach (var folder in candidateFolders.Distinct(StringComparer.OrdinalIgnoreCase))
    {
        var candidate = Path.Combine(folder, fileName);
        if (File.Exists(candidate))
        {
            return candidate;
        }
    }

    return null;
}

static async Task<BenchmarkSummary?> LoadBenchmarkSummary(string path)
{
    await using var stream = File.OpenRead(path);
    using var document = await JsonDocument.ParseAsync(stream).ConfigureAwait(false);
    var root = document.RootElement;

    var tests = new List<BenchmarkTest>();
    if (root.TryGetProperty("Tests", out var testsElement) && testsElement.ValueKind == JsonValueKind.Array)
    {
        foreach (var element in testsElement.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            tests.Add(new BenchmarkTest
            {
                TestName = element.GetString("TestName") ?? "",
                Users = element.GetDouble("Users"),
                Rps = element.GetDouble("RPS", "Rps"),
                SuccessRate = element.GetDouble("SuccessRate"),
                AvgResponseTime = element.GetDouble("AvgResponseTime", "AvgResponseTimeMs"),
                SuccessRequests = element.GetDouble("SuccessRequests"),
                ConflictRequests = element.GetDouble("ConflictRequests"),
                ErrorRequests = element.GetDouble("ErrorRequests"),
                MaxApiCpu = element.GetDouble("MaxApiCpu"),
                MaxApiMem = element.GetDouble("MaxApiMem"),
                MaxDbCpu = element.GetDouble("MaxDbCpu"),
                MaxDbMem = element.GetDouble("MaxDbMem")
            });
        }
    }

    return new BenchmarkSummary
    {
        Name = root.GetString("Name") ?? "",
        Timestamp = root.GetString("Timestamp") ?? "",
        MaxRps = root.GetDouble("MaxRPS", "MaxRps"),
        MaxUsers = root.GetDouble("MaxUsers"),
        AvgResponseTime = root.GetDouble("AvgResponseTime", "AvgResponseTimeMs"),
        Tests = tests
    };
}

static void WriteHeader(string title)
{
    Console.WriteLine("\n");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.BackgroundColor = ConsoleColor.DarkBlue;
    Console.WriteLine($" {title.ToUpperInvariant()} ");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(new string('=', 80));
    Console.ResetColor();
}

static void PrintMissingFileMessage(string label, string fileName)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ No se encontró el archivo de resultados de {label} ({fileName}).");
    Console.ResetColor();
    Console.WriteLine("Ejecuta primero los benchmarks correspondientes.");
    Environment.Exit(1);
}

static void PrintComparisonTable(IEnumerable<ComparisonRow> rows)
{
    var entries = rows.Where(row => row is not null).ToList();
    if (entries.Count == 0)
    {
        return;
    }

    var header = string.Format(CultureInfo.InvariantCulture, "{0,-30}{1,18}{2,18}{3,16}", "Métrica", "Node.js", ".NET", "Diferencia");
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.WriteLine(header);
    Console.WriteLine(new string('-', header.Length));
    Console.ResetColor();

    foreach (var entry in entries)
    {
        if (entry.IsText)
        {
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0,-30}{1,18}{2,18}", entry.Metric, entry.NodeText, entry.NetText));
            continue;
        }

        var line = string.Format(CultureInfo.InvariantCulture, "{0,-30}{1,18}{2,18}{3,16}", entry.Metric, entry.NodeDisplay, entry.NetDisplay, entry.DifferenceDisplay);
        Console.ForegroundColor = entry.Trend switch
        {
            ComparisonTrend.Positive => ConsoleColor.Green,
            ComparisonTrend.Negative => ConsoleColor.Red,
            _ => ConsoleColor.Gray
        };
        Console.WriteLine(line);
        Console.ResetColor();
    }
}

static string FormatPercentageChange(double target, double source)
{
    if (source <= 0)
    {
        return "0%";
    }

    var delta = ((target - source) / source) * 100;
    var magnitude = Math.Abs(delta).ToString("F1", CultureInfo.InvariantCulture);
    return delta >= 0 ? $"+{magnitude}%" : $"-{magnitude}%";
}

sealed record BenchmarkSummary
{
    public string Name { get; init; } = string.Empty;
    public string Timestamp { get; init; } = string.Empty;
    public double MaxRps { get; init; }
    public double MaxUsers { get; init; }
    public double AvgResponseTime { get; init; }
    public List<BenchmarkTest> Tests { get; init; } = new();
}

sealed record BenchmarkTest
{
    public string TestName { get; init; } = string.Empty;
    public double Users { get; init; }
    public double Rps { get; init; }
    public double SuccessRate { get; init; }
    public double AvgResponseTime { get; init; }
    public double SuccessRequests { get; init; }
    public double ConflictRequests { get; init; }
    public double ErrorRequests { get; init; }
    public double MaxApiCpu { get; init; }
    public double MaxApiMem { get; init; }
    public double MaxDbCpu { get; init; }
    public double MaxDbMem { get; init; }
}

sealed record ComparisonRow
{
    private ComparisonRow(string metric) => Metric = metric;

    public string Metric { get; }
    public bool IsText { get; private init; }
    public string NodeText { get; private init; } = string.Empty;
    public string NetText { get; private init; } = string.Empty;
    public string NodeDisplay { get; private init; } = string.Empty;
    public string NetDisplay { get; private init; } = string.Empty;
    public string DifferenceDisplay { get; private init; } = string.Empty;
    public ComparisonTrend Trend { get; private init; }

    public static ComparisonRow Text(string metric, string nodeValue, string netValue) => new(metric)
    {
        IsText = true,
        NodeText = nodeValue,
        NetText = netValue
    };

    public static ComparisonRow Numeric(string metric, double nodeValue, double netValue, bool higherIsBetter)
    {
        var delta = netValue - nodeValue;
        var deltaPercent = Math.Abs(nodeValue) <= double.Epsilon ? 0 : (delta / nodeValue) * 100;
        var trend = ComparisonTrend.Neutral;

        if (Math.Abs(delta) > double.Epsilon)
        {
            var improvement = higherIsBetter ? delta > 0 : delta < 0;
            var degraded = higherIsBetter ? delta < 0 : delta > 0;

            trend = improvement ? ComparisonTrend.Positive : degraded ? ComparisonTrend.Negative : ComparisonTrend.Neutral;
        }

        string deltaDisplay;
        if (Math.Abs(nodeValue) <= double.Epsilon)
        {
            if (Math.Abs(netValue) <= double.Epsilon)
            {
                deltaDisplay = "0";
            }
            else
            {
                var signSymbol = netValue >= 0 ? "+" : "-";
                deltaDisplay = string.Create(CultureInfo.InvariantCulture, $"{signSymbol}{Math.Abs(netValue):F2}");
            }
        }
        else
        {
            var magnitude = Math.Abs(deltaPercent).ToString("F1", CultureInfo.InvariantCulture);
            deltaDisplay = deltaPercent >= 0 ? $"+{magnitude}%" : $"-{magnitude}%";
        }

        return new ComparisonRow(metric)
        {
            NodeDisplay = nodeValue.ToString("F2", CultureInfo.InvariantCulture),
            NetDisplay = netValue.ToString("F2", CultureInfo.InvariantCulture),
            DifferenceDisplay = deltaDisplay,
            Trend = trend
        };
    }
}

enum ComparisonTrend
{
    Neutral,
    Positive,
    Negative
}

static class JsonElementExtensions
{
    public static string? GetString(this JsonElement element, string propertyName)
        => TryGetPropertyIgnoreCase(element, propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    public static double GetDouble(this JsonElement element, string propertyName, params string[] alternateNames)
    {
        if (!TryGetPropertyIgnoreCase(element, propertyName, out var property))
        {
            foreach (var alt in alternateNames)
            {
                if (!TryGetPropertyIgnoreCase(element, alt, out property))
                {
                    continue;
                }

                goto Resolve;
            }

            return 0;
        }

    Resolve:
        return property.ValueKind switch
        {
            JsonValueKind.Number when property.TryGetDouble(out var value) => value,
            JsonValueKind.String when double.TryParse(property.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed) => parsed,
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            _ => 0
        };
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string propertyName, out JsonElement property)
    {
        if (element.TryGetProperty(propertyName, out property))
        {
            return true;
        }

        foreach (var candidate in element.EnumerateObject())
        {
            if (string.Equals(candidate.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                property = candidate.Value;
                return true;
            }
        }

        property = default;
        return false;
    }
}
