using System.Runtime.InteropServices;

namespace Sample.Project.Syntax;

internal static class ProjectionBuffers
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Cell
    {
        public int Value;
        public int Offset;
    }

    public static int ScalePair(int first, int second)
    {
        Span<int> values = stackalloc int[2] { first, second };
        ReadOnlySpan<int> weights = stackalloc[] { 2, 3 };
        ref int primary = ref values[0];
        ref readonly int secondary = ref values[1];

        primary += weights[0];
        return (primary * weights[1]) + secondary;
    }

    public static int ReadBand(int first, int last)
    {
        scoped Span<int> row = stackalloc int[] { first, last };
        scoped ref int leading = ref row[0];
        scoped ref readonly int trailing = ref row[^1];

        leading += 2;
        return leading + trailing;
    }

    public static ref int FindEntry(int[] buffer, bool fromEnd) =>
        ref (fromEnd ? ref buffer[^1] : ref buffer[0]);

    public static int Sum(scoped ReadOnlySpan<int> rows)
    {
        int total = 0;
        foreach (ref readonly int row in rows) total += row;

        return total;
    }

    public static int Read(scoped ref readonly int value, int adjustment) => value + adjustment;

    public static int CompareAsBytes(int value)
    {
        unsafe
        {
            int* address = &value;
            byte* bytes = (byte*)address;
            return *bytes + sizeof (int);
        }
    }

    public static unsafe int Combine(Cell[] cells)
    {
        if (cells.Length == 0) return 0;

        Cell output = default;
        fixed (Cell* start = cells)
        {
            Cell* end = start + cells.Length;
            for (Cell* current = start; current < end; current++)
            {
                output.Value += current->Value;
                output.Offset += current->Offset;
            }
        }

        return output.Value + output.Offset;
    }

    public static unsafe int Apply(int seed)
    {
        delegate* managed<int,int> filter = &Snap;
        delegate*<int,int,int> combine = &CombineScores;

        return combine(filter(seed), filter(seed + 2));
    }

    public static unsafe int ApplyNative(
        delegate* unmanaged[Cdecl, SuppressGCTransition]<int, int> projector,
        int brightness
    ) => projector == null ? 0 : projector(brightness);

    public static int ReadAddress(nint address) => unsafe (*(int*)address);

    public static int TypedReading(int brightness)
    {
        TypedReference reference = __makeref (brightness);
        return __reftype (reference) == typeof(int) ? __refvalue (reference, int) : -1;
    }

    public static int InspectLegacyArguments(__arglist) => new ArgIterator(__arglist).GetRemainingCount();

    public static int InspectLegacyArguments(int a, int b) => InspectLegacyArguments(__arglist (a, b));

    private static int Snap(int value) => (value / 5) * 5;

    private static int CombineScores(int left, int right) => left + right;
}
