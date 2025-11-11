#!/usr/bin/env dotnet run
#:property TargetFramework=net10.0
#:property ImplicitUsings=enable
#:property Nullable=enable

var exitCode = AdrRenumberProgram.Run(args);
return exitCode;

static class AdrRenumberProgram
{
    public static int Run(string[] args)
    {
        var options = Options.Parse(args);
        var entries = AdrMapping.All;

        PrintHeader(options.Execute);

        if (!options.Execute)
        {
            PrintPlan(entries);
            PrintUsage();
            return 0;
        }

        return Execute(entries, options);
    }

    private static void PrintHeader(bool executing)
    {
        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("=============================================");
        Console.WriteLine(executing
            ? "  ADR Renumbering - Execution"
            : "  ADR Renumbering - Plan");
        Console.WriteLine("=============================================");
        Console.ForegroundColor = originalColor;
        Console.WriteLine();
    }

    private static void PrintPlan(IReadOnlyList<AdrRenumberEntry> entries)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"This plan will renumber {entries.Count} ADR files in chronological order.");
        Console.ResetColor();
        Console.WriteLine();

        foreach (var entry in entries.OrderBy(e => e.TargetName, StringComparer.Ordinal))
        {
            var oldLabel = entry.SourceName.PadRight(50);
            var newLabel = entry.TargetName.PadRight(50);
            Console.WriteLine($"  {oldLabel} -> {newLabel} (Date: {entry.Date})");
        }

        Console.WriteLine();
    }

    private static void PrintUsage()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("Usage suggestions:");
        Console.ResetColor();
        Console.WriteLine("  dotnet run --file scripts/docs/renumber-adrs.cs");
        Console.WriteLine("  dotnet run --file scripts/docs/renumber-adrs.cs -- --execute --dir docs/en/adr");
        Console.WriteLine("  dotnet run --file scripts/docs/renumber-adrs.cs -- --execute --dir docs/es/adr");
        Console.WriteLine();
        Console.WriteLine("Tips:");
        Console.WriteLine("  1. Run without --execute to review the plan.");
        Console.WriteLine("  2. Provide --dir pointing to the ADR folder (English or Spanish).");
        Console.WriteLine("  3. Commit resulting changes and update cross-references manually.");
        Console.WriteLine();
    }

    private static int Execute(IReadOnlyList<AdrRenumberEntry> entries, Options options)
    {
        var directory = string.IsNullOrWhiteSpace(options.Directory)
            ? Directory.GetCurrentDirectory()
            : Path.GetFullPath(options.Directory);

        if (!Directory.Exists(directory))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Directory not found: {directory}");
            Console.ResetColor();
            return 1;
        }

        Console.WriteLine($"Target directory: {directory}");
        Console.WriteLine();

        var tempDirectory = Path.Combine(directory, "temp_renumber");
        try
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
            Directory.CreateDirectory(tempDirectory);

            var missingFiles = new List<string>();
            var copiedFiles = 0;

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Copying files to temporary directory with new names...");
            Console.ResetColor();

            foreach (var entry in entries)
            {
                var sourcePath = Path.Combine(directory, entry.SourceName);
                if (!File.Exists(sourcePath))
                {
                    missingFiles.Add(entry.SourceName);
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"  [MISSING] {entry.SourceName}");
                    Console.ResetColor();
                    continue;
                }

                var destinationPath = Path.Combine(tempDirectory, entry.TargetName);
                File.Copy(sourcePath, destinationPath, true);
                Console.WriteLine($"  {entry.SourceName} -> {entry.TargetName}");
                copiedFiles++;
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Copied {copiedFiles} files");
            Console.ResetColor();

            if (missingFiles.Count > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Renumbering aborted because the following files were not found:");
                foreach (var missing in missingFiles)
                {
                    Console.WriteLine($"  {missing}");
                }
                Console.ResetColor();
                return 1;
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Deleting original files...");
            Console.ResetColor();
            foreach (var entry in entries)
            {
                var sourcePath = Path.Combine(directory, entry.SourceName);
                if (File.Exists(sourcePath))
                {
                    File.Delete(sourcePath);
                    Console.WriteLine($"  Deleted: {entry.SourceName}");
                }
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("Moving renamed files into place...");
            Console.ResetColor();
            foreach (var tempFile in Directory.GetFiles(tempDirectory, "*.md", SearchOption.TopDirectoryOnly))
            {
                var fileName = Path.GetFileName(tempFile);
                var destination = Path.Combine(directory, fileName);
                File.Move(tempFile, destination, true);
                Console.WriteLine($"  Moved: {fileName}");
            }

            Directory.Delete(tempDirectory, true);

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("Verification");
            Console.ResetColor();

            var finalFiles = Directory.EnumerateFiles(directory, "*.md", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileName)
                .Where(name => name is not null && name.Length >= 7 && char.IsDigit(name[0]))
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            foreach (var file in finalFiles)
            {
                Console.WriteLine($"  {file}");
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Renumbering complete.");
            Console.ResetColor();
            return 0;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Renumbering failed: " + ex.Message);
            Console.ResetColor();
            return 1;
        }
        finally
        {
            TryDeleteTemp(tempDirectory);
        }
    }

    private static void TryDeleteTemp(string tempDirectory)
    {
        try
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }

    private sealed record Options(bool Execute, string Directory)
    {
        public static Options Parse(string[] args)
        {
            var execute = false;
            string? directory = null;

            for (var index = 0; index < args.Length; index++)
            {
                var argument = args[index];
                switch (argument)
                {
                    case "--execute":
                        execute = true;
                        break;
                    case "--dir":
                    case "--directory":
                        directory = ReadValue(args, ref index);
                        break;
                    default:
                        if (argument.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase))
                        {
                            directory = argument["--dir=".Length..];
                        }
                        else if (argument.StartsWith("--directory=", StringComparison.OrdinalIgnoreCase))
                        {
                            directory = argument["--directory=".Length..];
                        }
                        else
                        {
                            throw new ArgumentException($"Unknown argument '{argument}'.");
                        }
                        break;
                }
            }

            return new Options(execute, directory ?? string.Empty);
        }

        private static string ReadValue(string[] args, ref int index)
        {
            if (index + 1 >= args.Length)
            {
                throw new ArgumentException($"Missing value for '{args[index]}'.");
            }

            index++;
            return args[index];
        }
    }

    private static class AdrMapping
    {
        public static IReadOnlyList<AdrRenumberEntry> All { get; } = new[]
        {
            new AdrRenumberEntry("001-docker-deployment.md", "001-docker-deployment.md", "2024-09-10"),
            new AdrRenumberEntry("002-observability-stack.md", "002-observability-stack.md", "2024-09-15"),
            new AdrRenumberEntry("003-api-contract-design.md", "003-api-contract-design.md", "2024-09-20"),
            new AdrRenumberEntry("004-3-tier-monolithic-architecture.md", "004-3-tier-monolithic-architecture.md", "2024-09-25"),
            new AdrRenumberEntry("005-use-pessimistic-locking.md", "005-use-pessimistic-locking.md", "2024-10-01"),
            new AdrRenumberEntry("006-implement-idempotency-pattern.md", "006-implement-idempotency-pattern.md", "2024-10-05"),
            new AdrRenumberEntry("007-two-phase-commit-for-weeks.md", "007-two-phase-commit-for-weeks.md", "2024-10-10"),
            new AdrRenumberEntry("008-complete-audit-trail.md", "008-complete-audit-trail.md", "2024-10-15"),
            new AdrRenumberEntry("019-mongodb-for-pilot0.md", "009-mongodb-for-pilot0.md", "2024-09-01"),
            new AdrRenumberEntry("020-nodejs-platform-pilot0.md", "010-nodejs-platform-pilot0.md", "2024-09-01"),
            new AdrRenumberEntry("021-express-framework-nodejs.md", "011-express-framework-nodejs.md", "2024-09-05"),
            new AdrRenumberEntry("030-split-mysql-for-nodejs.md", "012-split-mysql-for-nodejs.md", "2024-11-10"),
            new AdrRenumberEntry("032-split-typeorm-for-nodejs.md", "013-split-typeorm-for-nodejs.md", "2024-12-05"),
            new AdrRenumberEntry("028-react-frontend-shared.md", "014-react-frontend-shared.md", "2024-11-25"),
            new AdrRenumberEntry("012-jest-testing-framework.md", "015-jest-testing-framework.md", "2024-12-01"),
            new AdrRenumberEntry("027-testing-strategy-all-pilots.md", "016-testing-strategy-all-pilots.md", "2024-11-20"),
            new AdrRenumberEntry("022-dotnet10-csharp13-platform.md", "017-dotnet10-csharp13-platform.md", "2025-01-05"),
            new AdrRenumberEntry("031-split-postgresql-for-dotnet.md", "018-split-postgresql-for-dotnet.md", "2025-01-08"),
            new AdrRenumberEntry("024-minimal-apis-dotnet.md", "019-minimal-apis-dotnet.md", "2025-01-08"),
            new AdrRenumberEntry("033-split-dapper-for-dotnet.md", "020-split-dapper-for-dotnet.md", "2025-01-12"),
            new AdrRenumberEntry("023-xunit-testing-framework-dotnet.md", "021-xunit-testing-framework-dotnet.md", "2025-01-15"),
            new AdrRenumberEntry("025-http-files-api-testing.md", "022-http-files-api-testing.md", "2025-01-20"),
            new AdrRenumberEntry("015-adopt-cqrs-pattern.md", "023-adopt-cqrs-pattern.md", "2025-01-22"),
            new AdrRenumberEntry("026-decorator-pattern-cross-cutting.md", "024-decorator-pattern-cross-cutting.md", "2025-01-25"),
            new AdrRenumberEntry("029-blazor-wasm-dotnet.md", "025-blazor-wasm-dotnet.md", "2025-01-25"),
            new AdrRenumberEntry("016-scrutor-decorator-pattern.md", "026-scrutor-decorator-pattern.md", "2025-01-28"),
            new AdrRenumberEntry("017-fscheck-property-based-testing.md", "027-fscheck-property-based-testing.md", "2025-01-30"),
            new AdrRenumberEntry("018-stryker-mutation-testing.md", "028-stryker-mutation-testing.md", "2025-02-01"),
            new AdrRenumberEntry("013-http3-support-dotnet.md", "029-http3-support-dotnet.md", "2025-01-10"),
            new AdrRenumberEntry("014-adopt-languageext-functional-programming.md", "030-adopt-languageext-functional-programming.md", "2025-02-05"),
            new AdrRenumberEntry("009-database-selection.md", "031-database-selection.md", "2024-11-10"),
            new AdrRenumberEntry("010-orm-vs-micro-orm.md", "032-orm-vs-micro-orm.md", "2024-11-15"),
            new AdrRenumberEntry("011-typescript-nodejs-pilot.md", "033-typescript-nodejs-pilot.md", "2024-11-08")
        };
    }

    private sealed record AdrRenumberEntry(string SourceName, string TargetName, string Date);
}
