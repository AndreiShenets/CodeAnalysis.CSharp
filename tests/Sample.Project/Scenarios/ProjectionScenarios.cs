using static Sample.Project.Scenarios.ScenarioAssert;

namespace Sample.Project.Scenarios;

internal static class ProjectionScenarios
{
    [Scenario("A table accepts its highest visible cue")]
    public static void TableIncludesUpperBoundary()
    {
        Coordinate edge = new(70, 35);
        Coordinate above = edge with { Altitude = 36 };

        Equal(true, ProjectionRules.Accepts(Projection.Table, edge));
        Equal(false, ProjectionRules.Accepts(Projection.Table, above));
    }

    [Scenario("The wall excludes a cue outside its horizontal span")]
    public static void WallExcludesSideCue()
    {
        (Coordinate inRange, Coordinate outside) = (new(135, 23), new(136, 23));

        Equal(true, ProjectionRules.Accepts(Projection.Wall, inRange));
        Equal(false, ProjectionRules.Accepts(Projection.Wall, outside));
    }

    [Scenario("The brightest cue uses the positional description")]
    public static void OverheadCueWinsOverNote()
    {
        Observation cue = new("pinhole", new(111, 63), 9) { Highlighted = true, Note = "small trace" };

        Equal("overhead", ProjectionRules.Describe(cue));
        Equal(14, ProjectionRules.Priority(cue));
    }
}
