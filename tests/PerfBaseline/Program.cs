using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace PerfBaseline;

internal sealed class HarnessOptions
{
    public string Repo { get; set; } = FindRepo();

    public string Out { get; set; } = Path.Combine(FindRepo(), "artifacts", "perf", "harness.json");

    public int Iterations { get; set; } = 5;

    public TimeSpan Budget { get; set; } = TimeSpan.FromSeconds(300);

    public HashSet<string> Scenarios { get; set; } = ["stress", "sample"];

    public HashSet<string> Cases { get; set; } = ["nested", "collection", "methods", "fields", "binary"];

    public bool Counters { get; set; }

    public string? CliFormatted { get; set; }

    public bool Child { get; set; }

    public string? ChildCase { get; set; }

    public int ChildSize { get; set; }

    public string? ChildOp { get; set; }

    public string? Workload { get; set; }

    public int Repeat { get; set; } = 3;

    internal static HarnessOptions Parse(string[] args)
    {
        HarnessOptions options = new();

        for (int index = 0; index < args.Length; index++)
        {
            string Next() => args[++index];

            switch (args[index])
            {
                case "--repo": options.Repo = Path.GetFullPath(Next()); break;
                case "--out": options.Out = Path.GetFullPath(Next()); break;
                case "--iterations": options.Iterations = int.Parse(Next()); break;
                case "--budget": options.Budget = TimeSpan.FromSeconds(double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture)); break;
                case "--scenario": options.Scenarios = [.. Next().Split(',')]; break;
                case "--cases": options.Cases = [.. Next().Split(',')]; break;
                case "--counters": options.Counters = true; break;
                case "--cli-formatted": options.CliFormatted = Path.GetFullPath(Next()); break;
                case "--child": options.Child = true; break;
                case "--case": options.ChildCase = Next(); break;
                case "--size": options.ChildSize = int.Parse(Next()); break;
                case "--op": options.ChildOp = Next(); break;
                case "--workload": options.Workload = Next(); break;
                case "--repeat": options.Repeat = int.Parse(Next()); break;
                default: throw new ArgumentException($"Unknown argument '{args[index]}'");
            }
        }

        return options;
    }

    private static string FindRepo()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CodeAnalysis.CSharp.slnx")))
            {
                return directory.FullName;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}

internal static class Program
{
    private static int Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;

        HarnessOptions options = HarnessOptions.Parse(args);

        if (options.Child)
        {
            return StressScenarios.RunChildEntry(options);
        }

        Engine engine = Engine.Load();

        if (options.Workload is not null)
        {
            return RunWorkload(engine, options);
        }

        Dictionary<string, object?> environment =
            new()
            {
                ["commit"] = Git(options.Repo, "rev-parse", "HEAD"),
                ["srcStatus"] = Git(options.Repo, "status", "--porcelain", "--", "src") is { Length: > 0 } status ? status : "clean",
                ["runtime"] = RuntimeInformation.FrameworkDescription,
                ["os"] = RuntimeInformation.OSDescription,
                ["processArchitecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["serverGc"] = GCSettings.IsServerGC,
                ["gcLatency"] = GCSettings.LatencyMode.ToString(),
                ["roslyn"] = typeof(Microsoft.CodeAnalysis.SyntaxNode).Assembly.GetName().Version?.ToString(),
                ["analyzerAssembly"] = engine.AnalyzerAssembly.Location,
                ["analyzerAssemblyConfiguration"] = engine.AnalyzerAssembly.GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false).OfType<System.Reflection.AssemblyConfigurationAttribute>().FirstOrDefault()?.Configuration,
                ["analyzerAssemblyOptimized"] = IsOptimized(engine.AnalyzerAssembly),
                ["iterations"] = options.Iterations,
                ["budgetSeconds"] = options.Budget.TotalSeconds,
                ["counterBuild"] = Counters.IsInstrumented(engine)
            };

        Console.WriteLine(string.Join(Environment.NewLine, environment.Select(pair => $"{pair.Key}: {pair.Value}")));

        if (options.Counters != Counters.IsInstrumented(engine))
        {
            Console.Error.WriteLine(
                options.Counters
                    ? "--counters needs the instrumented build (apply tests/PerfBaseline/counters.patch)."
                    : "The analyzer assembly is instrumented; timing runs need the clean build."
            );

            return 2;
        }

        Stopwatch total = Stopwatch.StartNew();
        Dictionary<string, object?> verification = [];
        List<Series> series = [];
        Counters.Report? counters = null;

        if (options.Counters)
        {
            counters = Counters.Run(engine, options);
        }
        else
        {
            if (options.Scenarios.Contains("stress"))
            {
                series.AddRange(StressScenarios.Run(engine, options));
            }

            if (options.Scenarios.Contains("sample"))
            {
                series.AddRange(SampleScenarios.Run(engine, options, verification));
            }
        }

        environment["totalSeconds"] = Math.Round(total.Elapsed.TotalSeconds, 1);

        Directory.CreateDirectory(Path.GetDirectoryName(options.Out)!);

        File.WriteAllText(
            options.Out,
            JsonSerializer.Serialize(
                new { environment, verification, series, counters },
                new JsonSerializerOptions { WriteIndented = true }
            )
        );

        string markdown =
            "## Environment\n\n"
            + string.Join("\n", environment.Select(pair => $"- {pair.Key}: {pair.Value}"))
            + "\n\n## Verification\n\n"
            + string.Join("\n", verification.Select(pair => $"- {pair.Key}: {pair.Value}"))
            + "\n\n"
            + MarkdownReport.Render(series)
            + (counters is null ? "" : Counters.RenderMarkdown(counters));

        File.WriteAllText(Path.ChangeExtension(options.Out, ".md"), markdown);
        Console.WriteLine($"Wrote {options.Out} and {Path.ChangeExtension(options.Out, ".md")}");

        return 0;
    }

    /// <summary>
    /// Profiler mode: one warmup, then the named workload <see cref="HarnessOptions.Repeat"/> times with no
    /// measurement code around it, so a dotTrace or dotMemory snapshot covers only the workload.
    /// </summary>
    private static int RunWorkload(Engine engine, HarnessOptions options)
    {
        Counters.Workload workload =
            Workloads.All(engine, options, null, null, null)
                .First(candidate => candidate.Name == options.Workload);

        workload.Warmup();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Under dotTrace or dotMemory started with --use-api, collect only around the workload runs.
        JetBrains.Profiler.Api.MemoryProfiler.CollectAllocations(true);
        JetBrains.Profiler.Api.MemoryProfiler.GetSnapshot("before");
        JetBrains.Profiler.Api.MeasureProfiler.StartCollectingData();

        Console.WriteLine($"PROFILE-START {workload.Name}");
        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int index = 0; index < options.Repeat; index++)
        {
            Dictionary<string, object?> facts = workload.Run();
            Console.WriteLine($"  run {index + 1}: {string.Join(", ", facts.Select(pair => $"{pair.Key}={pair.Value}"))}");
        }

        stopwatch.Stop();
        JetBrains.Profiler.Api.MeasureProfiler.SaveData();
        JetBrains.Profiler.Api.MemoryProfiler.GetSnapshot("after");
        JetBrains.Profiler.Api.MemoryProfiler.CollectAllocations(false);

        Console.WriteLine($"PROFILE-END {workload.Name}: {stopwatch.Elapsed.TotalMilliseconds:N0} ms for {options.Repeat} runs");

        return 0;
    }

    private static bool IsOptimized(System.Reflection.Assembly assembly) =>
        assembly.GetCustomAttributes(typeof(DebuggableAttribute), false)
            .OfType<DebuggableAttribute>()
            .All(attribute => !attribute.IsJITOptimizerDisabled);

    private static string Git(string repo, params string[] arguments)
    {
        ProcessStartInfo startInfo = new("git") { RedirectStandardOutput = true, UseShellExecute = false, WorkingDirectory = repo };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(startInfo)!;
        string output = process.StandardOutput.ReadToEnd().Trim();
        process.WaitForExit();

        return output;
    }
}
