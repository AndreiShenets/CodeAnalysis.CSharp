namespace Sample.Project.Syntax;

internal static class ProjectionFlow
{
    public static string DescribeCue(object? cue, bool allowShortLabels)
    {
        string? description;
        switch (cue)
        {
            case 0:
                description = "no brightness";
                break;
            case 1:
                goto case 0;
            case int brightness when brightness > 1:
                description = $"brightness {brightness}";
                break;
            case string { Length: > 4 } label when allowShortLabels:
                description = label.Trim();
                break;
            case string:
                goto default;
            default:
                description = null;
                break;
        }

        if (description is null && allowShortLabels) goto fallback;

        return description ?? "unavailable";

    fallback:
        return "blank cue";
    }

    public static int ReadBands(string rows, Action<string> trace)
    {
        int count = 0;
        using (StringReader reader = new(rows))
        {
            try
            {
                while (reader.ReadLine() is { } line)
                {
                    if (line.Length == 0) continue;
                    if (line == "end") break;

                    count += int.Parse(line, CultureInfo.InvariantCulture);
                }
            }
            catch (FormatException error) when (error.Message.Length > 0)
            {
                trace($"Skipped a line after {count} units.");
            }
            catch (OverflowException)
            {
                throw;
            }
            finally
            {
                trace("Finished reading the display bands.");
            }
        }

        return count;
    }

    public static string LabelAt(int altitude, string? caption) =>
        altitude switch
        {
            < 0 or > 90 => throw new ArgumentOutOfRangeException(nameof(altitude)),
            >= 70 and <= 90 when caption is not null => $"upper: {caption}",
            > 35 when caption is { Length: > 4 } => $"mid: {caption}",
            var value when value % 2 == 0 => $"even altitude {value}",
            _ => "lower cue"
        };

    public static IEnumerable<int> Markers(int lower, int upper)
    {
        if (lower > upper) { yield break; }

        do
        {
            yield return lower;
            lower += 5;
        }
        while (lower <= upper);
    }
}
