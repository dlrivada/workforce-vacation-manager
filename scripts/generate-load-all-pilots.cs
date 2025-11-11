#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable
#:project Shared/ScriptSupport/ScriptSupport.csproj

using PilotScripts.Shared;
using System.Globalization;
using static PilotScripts.Shared.ScriptGlobals;

const string Pilot0BaseUrl = "http://localhost:3001";
const string NodeJsBaseUrl = "http://localhost:3000";
const string DotNetBaseUrl = "https://localhost:5000";

const string PeriodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
const string DeptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
const string WeekStart = "2025-11-04";

string[] dayPool =
{
    "2025-11-01",
    "2025-11-02",
    "2025-11-03",
    "2025-11-04",
    "2025-11-05"
};

var pilots = new[]
{
    new PilotContext(PilotKind.Legacy, "Pilot-0 (Baseline)", Pilot0BaseUrl, ConsoleColor.Red),
    new PilotContext(PilotKind.Modern, "Node.js", NodeJsBaseUrl, ConsoleColor.Green),
    new PilotContext(PilotKind.Modern, ".NET", DotNetBaseUrl, ConsoleColor.Blue)
};

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🚀 Generando carga en los 3 pilotos...");
Console.ResetColor();
Console.WriteLine();

await VerifyApisAsync(pilots).ConfigureAwait(false);
await BootstrapPilotsAsync(pilots).ConfigureAwait(false);

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📊 Generando carga de prueba (50 peticiones por piloto)...");
Console.ResetColor();

const int totalRequestsPerPilot = 50;
var stats = pilots.ToDictionary(p => p, p => new PilotStats(p));

for (var i = 1; i <= totalRequestsPerPilot; i++)
{
    var requestType = Random.Shared.Next(1, 11); // 1..10
    var day = dayPool[Random.Shared.Next(dayPool.Length)];

    var legacyStatus = await SendLegacyRequestAsync(pilots[0], day, requestType).ConfigureAwait(false);
    stats[pilots[0]].Record(legacyStatus);

    var nodeStatus = await SendModernRequestAsync(pilots[1], day, requestType).ConfigureAwait(false);
    stats[pilots[1]].Record(nodeStatus);

    var dotNetStatus = await SendModernRequestAsync(pilots[2], day, requestType).ConfigureAwait(false);
    stats[pilots[2]].Record(dotNetStatus);

    if (i % 10 == 0)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write(".");
        Console.ResetColor();
    }
}

Console.WriteLine();
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("✅ Carga generada completamente");
Console.ResetColor();
Console.WriteLine();

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("============ RESULTADOS ============");
Console.ResetColor();
Console.WriteLine();

foreach (var pilot in pilots)
{
    stats[pilot].PrintSummary();
    Console.WriteLine();
}

Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("====================================");
Console.ResetColor();
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("📊 Ahora puedes revisar los dashboards en Grafana:");
Console.ForegroundColor = ConsoleColor.White;
Console.WriteLine("   http://localhost:3002");
Console.ResetColor();
Console.WriteLine();
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("Dashboards disponibles:");
Console.ForegroundColor = ConsoleColor.White;
Console.WriteLine("  • Vacation System - Viability Assessment");
Console.WriteLine("  • Vacation System - Operational Health");
Console.WriteLine("  • Vacation System - Limits & Scalability");
Console.ResetColor();
Console.WriteLine();

static async Task VerifyApisAsync(IEnumerable<PilotContext> pilotContexts)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("🔍 Verificando disponibilidad de APIs...");
    Console.ResetColor();

    foreach (var pilot in pilotContexts)
    {
        var healthy = await CheckHealthAsync(pilot).ConfigureAwait(false);
        Console.ForegroundColor = healthy ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine(FormattableString.Invariant($"{(healthy ? "✅" : "❌")} {pilot.Name} - {(healthy ? "OK" : "NO DISPONIBLE")}"));
        Console.ResetColor();
    }

    Console.WriteLine();
}

static async Task<bool> CheckHealthAsync(PilotContext pilot)
{
    try
    {
        if (pilot.Kind == PilotKind.Modern)
        {
            return await TestApiHealth(pilot.BaseUrl).ConfigureAwait(false);
        }

        var response = await ApiGet(FormattableString.Invariant($"{pilot.BaseUrl}/health")).ConfigureAwait(false);
        return response.StatusCode == 200;
    }
    catch
    {
        return false;
    }
}

static async Task BootstrapPilotsAsync(IEnumerable<PilotContext> pilotContexts)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("🔄 Reseteando datos en los 3 pilotos...");
    Console.ResetColor();

    foreach (var pilot in pilotContexts)
    {
        try
        {
            var response = await ApiPost(FormattableString.Invariant($"{pilot.BaseUrl}/admin/bootstrap"), new { }).ConfigureAwait(false);
            if (response.StatusCode != 200)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(FormattableString.Invariant($"⚠️  Bootstrap de {pilot.Name} devolvió HTTP {response.StatusCode}"));
                Console.ResetColor();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine(FormattableString.Invariant($"⚠️  No se pudo resetear {pilot.Name}: {ex.Message}"));
            Console.ResetColor();
        }
    }

    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("✅ Datos reseteados");
    Console.ResetColor();
    Console.WriteLine();
}

static async Task<int> SendLegacyRequestAsync(PilotContext pilot, string day, int requestType)
{
    var employeeId = NewLegacyEmployeeId();
    object payload;

    if (requestType <= 7)
    {
        payload = new { type = "day", employeeId, day };
    }
    else if (requestType <= 9)
    {
        payload = new { type = "week", employeeId, startDay = WeekStart };
    }
    else
    {
        payload = new { type = "day", employeeId, day = "invalid-date" };
    }

    var response = await ApiPost(FormattableString.Invariant($"{pilot.BaseUrl}/request"), payload).ConfigureAwait(false);
    return response.StatusCode;
}

static async Task<int> SendModernRequestAsync(PilotContext pilot, string day, int requestType)
{
    var employeeIdHex = NewEmployeeHex();
    string endpoint;
    object payload;

    if (requestType <= 7)
    {
        endpoint = "/requests/day";
        payload = new { periodIdHex = PeriodIdHex, deptIdHex = DeptIdHex, employeeIdHex, day };
    }
    else if (requestType <= 9)
    {
        endpoint = "/requests/week";
        payload = new { periodIdHex = PeriodIdHex, deptIdHex = DeptIdHex, employeeIdHex, startDay = WeekStart };
    }
    else
    {
        endpoint = "/requests/day";
        payload = new { periodIdHex = PeriodIdHex, deptIdHex = DeptIdHex, employeeIdHex, day = "invalid-date" };
    }

    var response = await ApiPost(FormattableString.Invariant($"{pilot.BaseUrl}{endpoint}"), payload).ConfigureAwait(false);
    return response.StatusCode;
}

static string NewLegacyEmployeeId()
{
    var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    var randomSegment = Random.Shared.Next(1000, 10000).ToString("D4", CultureInfo.InvariantCulture);
    return FormattableString.Invariant($"emp-{timestamp}-{randomSegment}");
}

sealed record PilotContext(PilotKind Kind, string Name, string BaseUrl, ConsoleColor Color);

enum PilotKind
{
    Legacy,
    Modern
}

sealed class PilotStats
{
    private readonly PilotContext _context;

    public PilotStats(PilotContext context) => _context = context;

    public int Success { get; private set; }
    public int Conflict { get; private set; }
    public int Error { get; private set; }

    public void Record(int statusCode)
    {
        switch (statusCode)
        {
            case 200:
                Success++;
                break;
            case 409:
                Conflict++;
                break;
            default:
                Error++;
                break;
        }
    }

    public void PrintSummary()
    {
        Console.ForegroundColor = _context.Color;
        Console.WriteLine(FormattableString.Invariant($"{_context.Name}:"));
        Console.ResetColor();

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(FormattableString.Invariant($"  ✅ Exitosas:  {Success}"));
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(FormattableString.Invariant($"  ⚠️  Conflictos: {Conflict}"));
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(FormattableString.Invariant($"  ❌ Errores:    {Error}"));
        Console.ResetColor();
    }
}
