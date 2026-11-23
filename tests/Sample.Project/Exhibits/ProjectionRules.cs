namespace Sample.Project.Exhibits;

internal static class ProjectionRules
{
    public static bool Accepts(Projection projection, Coordinate coordinate) =>
        coordinate.InView && projection switch
        {
            Projection.Dome => coordinate.Azimuth is >= 0 and < 360,
            Projection.Wall => coordinate is { Azimuth: >= 45 and <= 135, Altitude: <= 60 },
            Projection.Table => coordinate is { Altitude: <= 35 },
            _ => false
        };

    public static string Describe(Observation observation) => observation switch
    {
        { Highlighted: true, Position.Altitude: > 60 } => "overhead",
        (_, (_, < 15), _) => "near the horizon",
        { Note: { Length: > 0 } note } => note,
        _ => "in view"
    };

    public static int Priority(Observation observation) =>
        observation.Highlighted
            ? observation.Brightness + 5
            : observation.Note is null
                ? observation.Brightness
                : observation.Brightness + 1;
}
