namespace Sample.Project.Syntax;

internal readonly struct LightLevel(int value) : IComparable<LightLevel>
{
    public int Value { get; } = value;

    public int CompareTo(LightLevel other) => Value.CompareTo(other.Value);

    public static LightLevel operator +(LightLevel left, LightLevel right) => new(left.Value+right.Value);

    public static LightLevel operator -(LightLevel left, LightLevel right) => new(left.Value-right.Value);

    public static implicit operator LightLevel(int value) => new(value);

    public static explicit operator int(LightLevel level) => level.Value;
}

internal sealed class ProjectionArithmetic(int seed)
{
    private readonly int _seed = seed;

    public int LastExposure { get; private set; }
    public string Label { get => field; init => field = value.Trim(); } = "paper";

    public (int Exposure, int Mask, bool NeedsReview) Adjust(int brightness, int offset, int width)
    {
        int exposure = Math.Max(1, brightness), mask = _seed, divisor = Math.Max(1, width);

        exposure += offset;
        exposure -= Math.Abs(offset / 2);
        exposure *= divisor;
        exposure /= divisor;
        exposure %= 100;

        mask &= 0xff;
        mask |= brightness & 0x7f;
        mask ^= offset | 0x03;
        mask <<= 2;
        mask >>= 1;
        mask >>>= 1;

        int sign = +offset;
        long encoded = ((long)brightness << 8) | (uint)(mask >>> 1);
        int wrapped = unchecked((int)(encoded ^ ~mask));
        int safeguarded = checked(exposure + Math.Clamp(divisor * sign, -500, 500));
        bool needsReview = exposure <= 1 || exposure >= 99 || (offset < 0 && exposure > 50);

        LastExposure = safeguarded;
        return (safeguarded, wrapped >> 4, needsReview);
    }

    public int WalkBands(int[] bands, int start, int end)
    {
        int score = 0;
        int forward = Math.Clamp(start, 0, bands.Length);
        int reverse = Math.Clamp(end, 0, bands.Length);

        while (forward < reverse)
        {
            int current = bands[forward++];
            if (current == 0) continue;

            int other = bands[--reverse];
            checked { score += current + other; }
        }

        int passes = 2;
        do
        {
            unchecked { score += (++forward) << passes; }
        }
        while (passes-- > 0);

        for (int i = reverse; i > 0; --i)
        {
            if (bands[i - 1] < 0) break;

            score += bands[i - 1] % 7;
        }

        return score;
    }

    public static int[] SliceBands(int[] bands)
    {
        if (bands is not [>= 0, ..var middle, > 0]) return [];

        int[] front = bands[..^1];
        int[] back = bands[1..];
        int[] center = bands[1..^1];
        return [front[0], ..middle, ..center, back[^1]];
    }

    public static (string? Upper, int Length) Summarize(object? input)
    {
        string? text = input as string;
        if (input is string && text is var copy && copy is not null)
        {
            return (copy.ToUpperInvariant(), copy.Length);
        }

        return (default(string), text?.Length ?? 0);
    }

    public static int ReadScale((int Low, int High) bounds)
    {
        (int low, int high) = bounds;
        Func<int, int> clamp = delegate(int value) { return Math.Clamp(value, low, high); };
        return clamp((low + high) / 2);
    }

    public static int ReadCenter(((int Left, int Right), int Offset) calibration)
    {
        var ((left, right), offset) = calibration;
        var (lower, upper) = (Math.Min(left, right), Math.Max(left, right));

        return lower + ((upper - lower) / 2) + offset;
    }
}
