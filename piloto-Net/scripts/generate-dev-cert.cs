#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable

using System.Diagnostics;

var certPassword = "YourSecurePassword123";
var certPath = "./https";
var certFile = Path.Combine(certPath, "aspnetapp.pfx");

if (!Directory.Exists(certPath))
{
    Directory.CreateDirectory(certPath);
    Success($"Created directory: {certPath}");
}

if (File.Exists(certFile))
{
    Warning($"Certificate already exists at: {certFile}");
    Console.Write("Do you want to regenerate it? (y/N): ");
    var response = Console.ReadLine();
    if (!string.Equals(response, "y", StringComparison.OrdinalIgnoreCase))
    {
        Failure("Cancelled");
        Environment.Exit(0);
    }

    File.Delete(certFile);
}

Info("🔐 Generating self-signed certificate...");

try
{
    await RunDotnetDevCerts("https --clean").ConfigureAwait(false);

    var createResult = await RunDotnetDevCerts($"https -ep \"{certFile}\" -p {certPassword} --trust").ConfigureAwait(false);

    if (createResult.ExitCode == 0)
    {
        Success("Certificate generated successfully!");
        Console.WriteLine();
        Info("📋 Certificate details:");
        Console.WriteLine($"   Path: {certFile}");
        Console.WriteLine($"   Password: {certPassword}");
        Console.WriteLine();
        Info("🚀 To use this certificate with Docker:");
        Console.WriteLine("   1. Update docker-compose.yml to mount the certificate");
        Console.WriteLine("   2. Set environment variables:");
        Console.WriteLine("      ASPNETCORE_Kestrel__Certificates__Default__Path=/https/aspnetapp.pfx");
        Console.WriteLine($"      ASPNETCORE_Kestrel__Certificates__Default__Password={certPassword}");
        Console.WriteLine();
        Success("HTTP/3 will be enabled when certificate is available");
        Environment.Exit(0);
    }
    else
    {
        Failure("Failed to generate certificate");
        if (!string.IsNullOrWhiteSpace(createResult.StandardError))
        {
            Console.WriteLine($"Error: {createResult.StandardError}");
        }

        Environment.Exit(1);
    }
}
catch (Exception ex)
{
    Failure($"Error: {ex.Message}");
    Environment.Exit(1);
}

static async Task<ProcessResult> RunDotnetDevCerts(string arguments)
{
    using var process = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"dev-certs {arguments}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    process.Start();
    var outputTask = process.StandardOutput.ReadToEndAsync();
    var errorTask = process.StandardError.ReadToEndAsync();

    await process.WaitForExitAsync().ConfigureAwait(false);

    return new ProcessResult(process.ExitCode, await outputTask.ConfigureAwait(false), await errorTask.ConfigureAwait(false));
}

static void Success(string message)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"✅ {message}");
    Console.ResetColor();
}

static void Warning(string message)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️  {message}");
    Console.ResetColor();
}

static void Failure(string message)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ {message}");
    Console.ResetColor();
}

static void Info(string message)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(message);
    Console.ResetColor();
}

internal sealed record ProcessResult(int ExitCode, string StandardOutput, string StandardError);
