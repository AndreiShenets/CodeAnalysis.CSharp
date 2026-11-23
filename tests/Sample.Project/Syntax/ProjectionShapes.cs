using System.Text;

namespace Sample.Project.Syntax;

internal readonly union ProjectionLabel(int, string);

internal union ProjectionResult<T>(T, InvalidDataException) where T : class;

internal static class ProjectionShapes
{
    public static ProjectionLabel SelectLabel(int brightness, string? caption) =>
        caption is null ? brightness : caption;

    public static ProjectionResult<string> ParseLabel(string? caption) =>
        caption is { Length: > 0 } ? caption.Trim() : new InvalidDataException("Missing display caption.");

    public static T Make<T>() where T : class, new() => new();

    public static (T? Minimum, T? Maximum) Limits<T>(T[] readings) where T : struct, IComparable<T> =>
        readings.Length switch
        {
            0 => (null, null),
            1 => (readings[0], readings[0]),
            _ => (readings.Min(), readings.Max())
        };

    public static int Combine<T>(T value, SpanReader<T> score) where T : allows ref struct => score(value);

    public static int UseSpans()
    {
        ReadOnlySpan<int> data = [1, 5, 9];
        return Combine(data, static (ReadOnlySpan<int> readings) => readings.Length);
    }

    public static int[,] Grid(int offset)
    {
        int[,] anchors = new int[,] { { 1, 2 }, { 3, 5 } };
        int[,] grid = new int[2, 2];
        int[] adjustments = new[] { offset, offset + 1 };

        for (int row = 0; row < grid.GetLength(0); row++)
        {
            for (int column = 0; column < grid.GetLength(1); column++)
            {
                grid[row, column] = anchors[row, column] + adjustments[row];
            }
        }

        return grid;
    }

    public static IReadOnlyDictionary<string, List<int>> Palettes(int[] start, int[] end)
    {
        List<int> inner = [with (capacity: start.Length+2), ..start, 7, 9];

        List<int> outer =
            [
                with
                (capacity: end.Length + 4),
                -2,
                ..end,
                8,
                13
            ];

        return new Dictionary<string, List<int>>
        {
            { "inner", inner },
            { "outer", outer },
            { "palette", new List<int> { 2, 4, 6 } }
        };
    }

    public static string ReadTemplate(string caption, int level)
    {
        ReadOnlySpan<byte> prefix = """
            cue:
            """u8;

        ReadOnlySpan<byte> suffix = ":end"u8;
        string quoted = @"a \ b";
        string field = $@"\{caption} level {level,4:X2}";

        return $"{Encoding.UTF8.GetString(prefix)}{quoted} | {field}{Encoding.UTF8.GetString(suffix)}";
    }

    internal delegate int SpanReader<T>(T values) where T : allows ref struct;
}
