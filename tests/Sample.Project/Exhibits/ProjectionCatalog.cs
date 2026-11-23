namespace Sample.Project.Exhibits;

internal interface IExhibitLookup
{
    bool TryFind(string label, out Exhibit? exhibit);
    event Action<Exhibit> Updated;
}

internal sealed class ProjectionCatalog : IExhibitLookup
{
    private readonly Dictionary<string, Exhibit> _exhibits;
    private readonly object _gate = new();
    private readonly TimeProvider _clock;
    private Action<Exhibit>? _updated;

    public ProjectionCatalog() : this([], TimeProvider.System) { }

    public ProjectionCatalog(
        IEnumerable<Exhibit> startingExhibits,
        TimeProvider clock
    )
    {
        _clock = clock;
        _exhibits = startingExhibits.ToDictionary(exhibit => exhibit.Label, StringComparer.OrdinalIgnoreCase);
    }

    event Action<Exhibit> IExhibitLookup.Updated
    {
        add { lock (_gate) { _updated += value; } }
        remove { lock (_gate) { _updated -= value; } }
    }

    public Exhibit? this[string label]
    {
        get { lock (_gate) return _exhibits.GetValueOrDefault(label); }
    }

    public event Action<string>? Removed;

    bool IExhibitLookup.TryFind(string label, out Exhibit? exhibit)
    {
        exhibit = this[label];
        return exhibit != null;
    }

    public CatalogSnapshot Snapshot()
    {
        lock (_gate)
        {
            return new(
                _clock.GetUtcNow(),
                _exhibits.Values.OrderBy(exhibit => exhibit.Label, StringComparer.Ordinal).ToArray()
            );
        }
    }

    public UpdateOutcome Stage(
        Exhibit incoming,
        bool acceptOlderRevision = false,
        Action<string>? trace = null
    )
    {
        if (string.IsNullOrWhiteSpace(incoming.Label))
        {
            return new(UpdateState.Rejected, 0, "A label is required.");
        }

        Exhibit candidate = Normalize(incoming);
        Action<Exhibit>? updated;
        bool added;

        lock (_gate)
        {
            added = !_exhibits.TryGetValue(candidate.Label, out Exhibit? previous);
            if (previous is not null && previous.Revision > candidate.Revision && !acceptOlderRevision)
            {
                return new(UpdateState.Rejected, previous.Revision, "A newer revision is already staged.");
            }

            if (previous is not null && Matches(previous, candidate))
            {
                return new(UpdateState.Unchanged, previous.Revision, "No change to the projection.");
            }

            _exhibits[candidate.Label] = candidate;
            updated = _updated;
        }

        trace?.Invoke($"{candidate.Label}: revision {candidate.Revision}");
        updated?.Invoke(candidate);

        return new(
            added ? UpdateState.Added : UpdateState.Replaced,
            candidate.Revision,
            added ? "Projection staged." : "Projection replaced."
        );
    }

    public bool Remove(string label, int? expectedRevision = null)
    {
        lock (_gate)
        {
            if (!_exhibits.TryGetValue(label, out Exhibit? found)
                || (expectedRevision.HasValue && expectedRevision.Value != found.Revision))
            {
                return false;
            }

            _exhibits.Remove(label);
        }

        Removed?.Invoke(label);
        return true;
    }

    public async Task<UpdateOutcome[]> StageAsync(
        IAsyncEnumerable<Exhibit> exhibits,
        bool acceptOlderRevision,
        CancellationToken cancellationToken
    )
    {
        List<UpdateOutcome> accepted = [];

        await foreach (Exhibit exhibit in exhibits.WithCancellation(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            accepted.Add(Stage(exhibit, acceptOlderRevision));
        }

        return accepted.ToArray();
    }

    public IReadOnlyList<Observation> FindVisible(
        Projection projection,
        int minimumBrightness,
        Func<Observation, bool>? filter = null
    )
    {
        CatalogSnapshot snapshot = Snapshot();
        filter ??= static _ => true;

        return
            snapshot.Exhibits
                .Where(exhibit => exhibit.Projection == projection)
                .SelectMany(exhibit => exhibit.Observations)
                .Where(observation =>
                    observation.Brightness >= minimumBrightness
                    && ProjectionRules.Accepts(projection, observation.Position)
                    && filter(observation)
                )
                .OrderByDescending(ProjectionRules.Priority)
                .ThenBy(observation => observation.Label, StringComparer.Ordinal)
                .ToArray();
    }

    public IEnumerable<(string Caption, int Count)> Summarize(Projection projection)
    {
        CatalogSnapshot snapshot = Snapshot();
        foreach (Exhibit exhibit in snapshot.Exhibits)
        {
            if (exhibit.Projection != projection) continue;

            int visible = exhibit.Observations.Count(observation => ProjectionRules.Accepts(projection, observation.Position));
            if (visible is 0)
            {
                continue;
            }

            yield return (exhibit.Caption, visible);
        }
    }

    public IEnumerable<ScheduleSlot> Schedule(int firstMinute, int lastMinute)
    {
        if (firstMinute >= lastMinute) yield break;

        CatalogSnapshot snapshot = Snapshot();
        int minute = firstMinute;

        foreach (Exhibit exhibit in snapshot.Exhibits)
        {
            int length = exhibit.Observations.Length switch
            {
                0 => 2,
                <= 3 => 5,
                _ => 8
            };

            if (minute + length > lastMinute)
            {
                yield break;
            }

            yield return new(exhibit.Label, new SessionWindow(TimeSpan.FromMinutes(minute), TimeSpan.FromMinutes(minute + length)));
            minute += length;
        }
    }

    public async ValueTask WriteSnapshotAsync(TextWriter writer, CancellationToken cancellationToken)
    {
        CatalogSnapshot snapshot = Snapshot();
        foreach ((string label, Projection projection, Observation[] observations) in snapshot.Exhibits)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteLineAsync($"{label,-18} {projection,-6} ({observations.Length} cues)");

            foreach (Observation observation in observations)
            {
                string text =
                    $"""
                    {observation.Label,16}: {observation.Position.Azimuth,3} / {observation.Position.Altitude,2}
                    """;

                await writer.WriteLineAsync(text);
            }
        }
    }

    private static Exhibit Normalize(Exhibit exhibit)
    {
        Observation[] observations =
            exhibit.Observations
                .Where(observation => !string.IsNullOrWhiteSpace(observation.Label))
                .Select(observation => observation with
                {
                    Label = observation.Label.Trim(),
                    Brightness = Math.Clamp(observation.Brightness, 0, 10),
                    Note = string.IsNullOrWhiteSpace(observation.Note) ? null : observation.Note.Trim()
                })
                .ToArray();

        return exhibit with { Label = exhibit.Label.Trim(), Caption = exhibit.Caption.Trim(), Observations = observations };
    }

    private static bool Matches(Exhibit previous, Exhibit incoming) =>
        previous.Label == incoming.Label
        && previous.Projection == incoming.Projection
        && previous.Caption == incoming.Caption
        && previous.Revision == incoming.Revision
        && previous.Observations.SequenceEqual(incoming.Observations);
}
