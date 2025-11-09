#!/usr/bin/env dotnet-script
// test-api.csx
// .NET Pilot API validation tests
// Migrated from PowerShell to C# script

#load "Shared/TestHelpers.csx"
#load "Shared/DockerHelpers.csx"

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

// Configuration
var config = new
{
    BaseUrl = "https://localhost:5000",
    PeriodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    DeptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    Day1 = "2025-11-01",
    Day2 = "2025-11-02",
    Day3 = "2025-11-10",
    WeekStart = "2025-11-03"
};

// Initialize test runner
var runner = new TestRunner();

// Prepare test data
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔄 Preparing test data...");
Console.ResetColor();

try
{
    var bootstrapResponse = await ApiPost($"{config.BaseUrl}/admin/bootstrap", new { });
    if (bootstrapResponse.StatusCode == 200)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Test data created successfully");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"⚠️ Could not create test data: HTTP {bootstrapResponse.StatusCode}");
        Console.ResetColor();
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️ Error preparing data: {ex.Message}");
    Console.ResetColor();
}

// Test 1: Health check
var healthPassed = await TestApiHealth(config.BaseUrl);
runner.AddResult("health endpoint", healthPassed, "");

// Test 2: Basic day request
var emp1 = NewEmployeeHex();
var response = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp1,
        day = config.Day1
    }
);

runner.AddResult(
    $"day request success ({config.Day1} EMP)",
    response.StatusCode == 200 && response.Body?.status == "SUCCESS",
    $"HTTP {response.StatusCode}"
);

// Test 3: Idempotency
var idempotencyKey = "demo-idem-01";
var headers = new Dictionary<string, string> { { "Idempotency-Key", idempotencyKey } };
var emp2 = NewEmployeeHex();

var response1 = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp2,
        day = config.Day2
    },
    headers
);

var response2 = await ApiPost(
    $"{config.BaseUrl}/requests/day",
    new
    {
        periodIdHex = config.PeriodId,
        deptIdHex = config.DeptId,
        employeeIdHex = emp2,
        day = config.Day2
    },
    headers
);

var idempotencyPassed = (
    response1.StatusCode == 200 &&
    response2.StatusCode == 200 &&
    response1.Body?.status == response2.Body?.status &&
    response1.Body?.day == response2.Body?.day
);

Console.WriteLine($"DEBUG 1a: {response1.Body?.status} {response1.Body?.day} {response1.Body?.slotId}");
Console.WriteLine($"DEBUG 1b: {response2.Body?.status} {response2.Body?.day} {response2.Body?.slotId}");

runner.AddResult(
    "idempotency same key returns same result",
    idempotencyPassed,
    $"HTTP {response1.StatusCode}/{response2.StatusCode}"
);

// Test 4: Overbooking protection (4 requests for same day)
var emp3 = NewEmployeeHex();
var emp4 = NewEmployeeHex();
var emp5 = NewEmployeeHex();
var emp6 = NewEmployeeHex();

var r3a = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp3,
    day = config.Day3
});

var r3b = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp4,
    day = config.Day3
});

var r3c = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp5,
    day = config.Day3
});

var r3d = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp6,
    day = config.Day3
});

var overbookingPassed = (
    r3a.StatusCode == 200 &&
    r3b.StatusCode == 200 &&
    r3c.StatusCode == 200 &&
    r3d.StatusCode == 409
);

runner.AddResult(
    "overbooking protection (<=3 per day)",
    overbookingPassed,
    $"HTTP: {r3a.StatusCode}/{r3b.StatusCode}/{r3c.StatusCode}/{r3d.StatusCode}"
);

// Test 5: Week request
var weekResponse = await ApiPost($"{config.BaseUrl}/requests/week", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = NewEmployeeHex(),
    startDay = config.WeekStart
});

runner.AddResult(
    $"week request success ({config.WeekStart})",
    weekResponse.StatusCode == 200 && weekResponse.Body?.status == "SUCCESS",
    $"HTTP {weekResponse.StatusCode}"
);

// Test 6: Input validation
var r5a = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp1,
    day = "1900-01-01"
});

var r5b = await ApiPost($"{config.BaseUrl}/requests/day", new
{
    periodIdHex = config.PeriodId,
    deptIdHex = config.DeptId,
    employeeIdHex = emp1,
    day = "01-10-2025"
});

runner.AddResult(
    "input validation (invalid dates)",
    (r5a.StatusCode >= 400) && (r5b.StatusCode >= 400),
    $"HTTP {r5a.StatusCode}/{r5b.StatusCode}"
);

// Test 7: Database validation - no more than 3 ALLOCATED per day
var query1 = $@"
SELECT day, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{config.WeekStart}' AND '{config.WeekStart}'
GROUP BY day
HAVING COUNT(*) > 3;
";

try
{
    var dbResult1 = await DockerHelpers.PostgreSqlQuery(query1);
    runner.AddResult(
        "DB: no more than 3 ALLOCATED per day",
        string.IsNullOrWhiteSpace(dbResult1),
        ""
    );
}
catch (Exception ex)
{
    runner.AddResult(
        "DB: no more than 3 ALLOCATED per day",
        false,
        $"Error: {ex.Message}"
    );
}

// Test 8: Database validation - no duplicate (day, slot_no)
var query2 = $@"
SELECT day, slot_no, COUNT(*) AS cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '{config.WeekStart}' AND '{config.WeekStart}'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
";

try
{
    var dbResult2 = await DockerHelpers.PostgreSqlQuery(query2);
    runner.AddResult(
        "DB: no duplicate ALLOCATED for same day+slot",
        string.IsNullOrWhiteSpace(dbResult2),
        ""
    );
}
catch (Exception ex)
{
    runner.AddResult(
        "DB: no duplicate ALLOCATED for same day+slot",
        false,
        $"Error: {ex.Message}"
    );
}

// Informational queries
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent audit events ---");
Console.ResetColor();

try
{
    var auditQuery = @"
    SELECT id, created_at, type, data AS details
    FROM audit_events
    ORDER BY id DESC LIMIT 10;
    ";
    var auditResult = await DockerHelpers.PostgreSqlQuery(auditQuery);
    Console.WriteLine(auditResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Error querying audit events: {ex.Message}");
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("\n--- Recent idempotency keys ---");
Console.ResetColor();

try
{
    var idempQuery = @"
    SELECT id, scope, key, created_at
    FROM idempotency_keys
    ORDER BY id DESC LIMIT 10;
    ";
    var idempResult = await DockerHelpers.PostgreSqlQuery(idempQuery);
    Console.WriteLine(idempResult);
}
catch (Exception ex)
{
    Console.WriteLine($"Error querying idempotency keys: {ex.Message}");
}

// Print summary
runner.PrintSummary();

// Exit with appropriate code
Environment.Exit(runner.GetExitCode());
