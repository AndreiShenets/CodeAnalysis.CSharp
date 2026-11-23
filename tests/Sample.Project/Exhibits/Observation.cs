namespace Sample.Project.Exhibits;

internal readonly record struct Coordinate(int Azimuth, int Altitude)
{
    public bool InView => Altitude is >= 0 and <= 90;
}

internal sealed record Observation(string Label, Coordinate Position, int Brightness)
{
    public string? Note { get; init; }
    public bool Highlighted { get; init; }
}

internal sealed record Exhibit(string Label, Projection Projection, Observation[] Observations)
{
    public string Caption { get; init; } = "untitled";
    public int Revision { get; init; }
}

internal readonly record struct SessionWindow(TimeSpan Start, TimeSpan End)
{
    public TimeSpan Duration => End - Start;
}
