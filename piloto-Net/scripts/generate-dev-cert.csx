#!/usr/bin/env dotnet-script
// generate-dev-cert.csx
// Generate self-signed certificate for HTTP/3 development/testing
// This certificate is NOT for production use
// Migrated from PowerShell to C# script

using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

var certPassword = "YourSecurePassword123";
var certPath = "./https";
var certFile = Path.Combine(certPath, "aspnetapp.pfx");

// Create directory if it doesn't exist
if (!Directory.Exists(certPath))
{
    Directory.CreateDirectory(certPath);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"✅ Created directory: {certPath}");
    Console.ResetColor();
}

// Check if certificate already exists
if (File.Exists(certFile))
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"⚠️  Certificate already exists at: {certFile}");
    Console.ResetColor();
    Console.Write("Do you want to regenerate it? (y/N): ");
    var response = Console.ReadLine();
    if (response?.ToLower() != "y")
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("❌ Cancelled");
        Console.ResetColor();
        Environment.Exit(0);
    }
    File.Delete(certFile);
}

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("🔐 Generating self-signed certificate...");
Console.ResetColor();

try
{
    // Clean existing dev certs
    var cleanProcess = Process.Start(new ProcessStartInfo
    {
        FileName = "dotnet",
        Arguments = "dev-certs https --clean",
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    });
    await cleanProcess.WaitForExitAsync();

    // Create new dev cert
    var createProcess = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"dev-certs https -ep \"{certFile}\" -p {certPassword} --trust",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    createProcess.Start();
    var output = await createProcess.StandardOutput.ReadToEndAsync();
    var error = await createProcess.StandardError.ReadToEndAsync();
    await createProcess.WaitForExitAsync();

    if (createProcess.ExitCode == 0)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ Certificate generated successfully!");
        Console.ResetColor();
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("📋 Certificate details:");
        Console.ResetColor();
        Console.WriteLine($"   Path: {certFile}");
        Console.WriteLine($"   Password: {certPassword}");
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("🚀 To use this certificate with Docker:");
        Console.ResetColor();
        Console.WriteLine("   1. Update docker-compose.yml to mount the certificate");
        Console.WriteLine("   2. Set environment variables:");
        Console.WriteLine("      ASPNETCORE_Kestrel__Certificates__Default__Path=/https/aspnetapp.pfx");
        Console.WriteLine($"      ASPNETCORE_Kestrel__Certificates__Default__Password={certPassword}");
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ HTTP/3 will be enabled when certificate is available");
        Console.ResetColor();

        Environment.Exit(0);
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("❌ Failed to generate certificate");
        if (!string.IsNullOrWhiteSpace(error))
        {
            Console.WriteLine($"Error: {error}");
        }
        Console.ResetColor();
        Environment.Exit(1);
    }
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"❌ Error: {ex.Message}");
    Console.ResetColor();
    Environment.Exit(1);
}
