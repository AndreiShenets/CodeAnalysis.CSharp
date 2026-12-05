using System.Diagnostics;
using System.Text;
using System.Text.Json.Serialization;

namespace PerfBaseline;

internal sealed record Iteration(double Ms, double ThreadAllocMb, double TotalAllocMb);

/// <summary>One measured operation on one input: every iteration, its stats, facts and how it ended.</summary>
internal sealed class Series
{
    public required string Scenario { get; init; }

    public required string Case { get; init; }

    public required string Size { get; init; }

    public required string Op { get; init; }

    public List<Iteration> Iterations { get; } = [];

    /// <summary>Facts from the first iteration: diagnostic counts, changed flags, verification results.</summary>
    public Dictionary<string, object?> Facts { get; } = [];

    /// <summary>"ok", or why the series stopped: timeout, budget, exception.</summary>
    public string Outcome { get; set; } = "ok";

    public double? MinMs => Iterations.Count == 0 ? null : Iterations.Min(iteration => iteration.Ms);

    public double? MedianMs => Median(Iterations.Select(iteration => iteration.Ms));

    public double? MaxMs => Iterations.Count == 0 ? null : Iterations.Max(iteration => iteration.Ms);

    public double? MedianThreadAllocMb => Median(Iterations.Select(iteration => iteration.ThreadAllocMb));

    public double? MedianTotalAllocMb => Median(Iterations.Select(iteration => iteration.TotalAllocMb));

    [JsonIgnore]
    public string Key => $"{Scenario}/{Case}/{Size}/{Op}";

    internal static double? Median(IEnumerable<double> values)
    {
        double[] sorted = values.Order().ToArray();

        if (sorted.Length == 0)
        {
            return null;
        }

        return sorted.Length % 2 == 1
            ? sorted[sorted.Length / 2]
            : (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2;
    }
}

internal static class Measure
{
    /// <summary>
    /// Runs <paramref name="body"/> up to <paramref name="iterations"/> times after a full GC, recording wall time,
    /// the calling thread's allocations and the process-wide allocations. Stops early when the next iteration would
    /// exceed <paramref name="budget"/>, when an iteration hits <paramref name="timeout"/>, or on an exception.
    /// The first iteration's facts are kept.
    /// </summary>
    internal static Series Run(
        Series series,
        int iterations,
        TimeSpan budget,
        TimeSpan? timeout,
        Func<CancellationToken, Dictionary<string, object?>?> body
    )
    {
        Stopwatch total = Stopwatch.StartNew();

        for (int index = 0; index < iterations; index++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            using CancellationTokenSource cancellation = timeout is null ? new() : new(timeout.Value);
            long threadBefore = GC.GetAllocatedBytesForCurrentThread();
            long totalBefore = GC.GetTotalAllocatedBytes(precise: true);
            Stopwatch stopwatch = Stopwatch.StartNew();
            Dictionary<string, object?>? facts;

            try
            {
                facts = body(cancellation.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                series.Outcome = $"timed out after {timeout!.Value.TotalSeconds:N0} s (iteration {index + 1})";
                series.Facts["timedOutAtMs"] = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1);
                Log(series);

                return series;
            }
            catch (Exception exception)
            {
                Exception root = exception is AggregateException { InnerException: { } inner } ? inner : exception;
                series.Outcome = $"{root.GetType().Name}: {root.Message}";
                series.Facts["exceptionAtMs"] = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 1);
                series.Facts["exceptionType"] = root.GetType().FullName;
                Log(series);

                return series;
            }

            stopwatch.Stop();

            Iteration iteration =
                new(
                    Math.Round(stopwatch.Elapsed.TotalMilliseconds, 2),
                    Math.Round((GC.GetAllocatedBytesForCurrentThread() - threadBefore) / 1048576.0, 2),
                    Math.Round((GC.GetTotalAllocatedBytes(precise: true) - totalBefore) / 1048576.0, 2)
                );

            series.Iterations.Add(iteration);

            if (index == 0 && facts is not null)
            {
                foreach ((string key, object? value) in facts)
                {
                    series.Facts[key] = value;
                }
            }

            if (index + 1 < iterations && total.Elapsed + stopwatch.Elapsed > budget)
            {
                series.Outcome = $"budget: {index + 1} of {iterations} iterations within {budget.TotalSeconds:N0} s";

                break;
            }
        }

        Log(series);

        return series;
    }

    /// <summary>Runs an action untimed to JIT and warm caches; failures are reported, not thrown.</summary>
    internal static void Warmup(string label, int times, TimeSpan budget, Action action)
    {
        Stopwatch stopwatch = Stopwatch.StartNew();

        for (int index = 0; index < times && stopwatch.Elapsed < budget; index++)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Console.WriteLine($"  warmup {label} failed: {exception.GetType().Name}: {exception.Message}");

                return;
            }
        }

        Console.WriteLine($"  warmup {label}: {stopwatch.Elapsed.TotalSeconds:N2} s");
    }

    private static void Log(Series series)
    {
        string times = string.Join(", ", series.Iterations.Select(iteration => iteration.Ms.ToString("N1")));
        string facts = string.Join(", ", series.Facts.Select(pair => $"{pair.Key}={pair.Value}"));

        Console.WriteLine(
            $"  {series.Key}: [{times}] ms median {series.MedianMs:N1} ms, thread alloc {series.MedianThreadAllocMb:N1} MB, "
            + $"total alloc {series.MedianTotalAllocMb:N1} MB; {facts}; {series.Outcome}"
        );
    }
}

internal static class MarkdownReport
{
    internal static string Render(IEnumerable<Series> allSeries)
    {
        StringBuilder builder = new();

        foreach (IGrouping<string, Series> scenario in allSeries.GroupBy(series => series.Scenario))
        {
            builder.AppendLine($"### {scenario.Key}");
            builder.AppendLine();
            builder.AppendLine("| Case | Size | Op | n | Min ms | Median ms | Max ms | Thread alloc MB | Total alloc MB | Facts | Outcome |");
            builder.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");

            foreach (Series series in scenario)
            {
                string facts = string.Join("; ", series.Facts.Select(pair => $"{pair.Key}={pair.Value}"));

                builder.AppendLine(
                    $"| {series.Case} | {series.Size} | {series.Op} | {series.Iterations.Count} | {series.MinMs:N1} | "
                    + $"{series.MedianMs:N1} | {series.MaxMs:N1} | {series.MedianThreadAllocMb:N1} | "
                    + $"{series.MedianTotalAllocMb:N1} | {facts} | {series.Outcome} |"
                );
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }
}
