namespace Sample.Project.Exhibits;

internal sealed class ExhibitDraft(string label)
{
    private readonly List<Observation> _observations = [];
    private string? _caption;
    private Projection _projection = Projection.Dome;
    private int _revision;

    public ExhibitDraft WithCaption(string caption)
    {
        _caption = caption;
        return this;
    }

    public ExhibitDraft On(Projection projection)
    {
        _projection = projection;
        return this;
    }

    public ExhibitDraft AtRevision(int revision)
    {
        _revision = revision;
        return this;
    }

    public ExhibitDraft Add(string label, int azimuth, int altitude, int brightness, string? note = null)
    {
        Observation observation =
            new(label, new Coordinate(azimuth, altitude), brightness)
            {
                Note = note,
                Highlighted = brightness > 7
            };

        _observations.Add(observation);
        return this;
    }

    public Exhibit Build() =>
        new(label, _projection, _observations.ToArray())
        {
            Caption = _caption ?? label,
            Revision = _revision
        };
}
