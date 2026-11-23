using System.Text;
using Sample.Project.Layouts;
using Sample.Project.Scenarios;
using View = Sample.Project.Exhibits.Projection;
using static Sample.Project.Exhibits.ProjectionRules;

string mode = args.FirstOrDefault() ?? "summary";
CancellationToken cancellationToken = CancellationToken.None;
using StringWriter output = new(CultureInfo.InvariantCulture);

Exhibit earlyDome =
    new ExhibitDraft("copper-halo")
        .On(View.Dome)
        .WithCaption("Low lights before the first chime")
        .Add("horizon bead", azimuth: 82, altitude: 14, brightness: 4)
        .Add("tilted ring", azimuth: 235, altitude: 48, brightness: 8, note: "first cue")
        .Add("borrowed glow", azimuth: 312, altitude: 67, brightness: 9)
        .AtRevision(2)
        .Build();

Exhibit lateDome =
    new ExhibitDraft("linen-arc")
        .On(View.Dome)
        .WithCaption("Scattered points after the second chime")
        .Add("faint knot", 128, 12, 3)
        .Add("silver seam", 14, 58, 8)
        .Add("folded crescent", 350, 73, 6, "closing cue")
        .Build();

Exhibit wall =
    new ExhibitDraft("paper-meridian").On(View.Wall).Add("slant", 85, 31, 5).Add("margin", 200, 17, 7).Build();

Exhibit table = new ExhibitDraft("plum-grid").On(View.Table).Add("square", 90, 23, 8, "near edge").Build();
Exhibit[] exhibits = [earlyDome,lateDome,wall,table];

Dictionary<View, SessionWindow> windows =
    new()
    {
        [View.Dome] = new(TimeSpan.FromMinutes(8), TimeSpan.FromMinutes(33)),
        [View.Wall] = new(TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(18)),
        [View.Table] = new(TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(14))
    };

if (mode is "scenarios" or "all")
{
    int passed = await ExhibitScenarios.RunAsync(cancellationToken);
    passed += await LayoutCases.RunAsync(cancellationToken);
    await output.WriteLineAsync($"Scenarios passed: {passed}");
}
else if (mode is not ("summary" or "details" or "schedule" or "catalog" or "notes" or "workshop"))
{
    await output.WriteLineAsync($"Unrecognized display mode: {mode}");
}

if (mode is "summary" or "details" or "all")
{
    await WriteOverviewAsync(exhibits, output, mode is not "summary", cancellationToken);
}

if (mode is "schedule" or "all")
{
    await WriteScheduleAsync(exhibits, windows, output, cancellationToken);
}

if (mode is "catalog" or "all")
{
    await StageCatalogAsync(exhibits, output, cancellationToken);
}

if (mode is "notes" or "all")
{
    await WriteCuratorNotesAsync(exhibits, output, cancellationToken);
}

if (mode is "workshop" or "all")
{
	await WriteWorkshopAsync(output,cancellationToken);
}

string banner = """
    /\   Paper sky
    \/   Projection notes
    """;

Console.WriteLine(banner);
Console.Write(output.ToString());

static async Task WriteOverviewAsync(
    IEnumerable<Exhibit> exhibits,
    TextWriter output,
    bool showRows,
    CancellationToken cancellationToken
)
{
    IEnumerable<Exhibit> ordered =
        exhibits
            .OrderBy(exhibit => exhibit.Projection)
            .ThenBy(exhibit => exhibit.Label, StringComparer.Ordinal);

    await foreach (Exhibit exhibit in VisitAsync(ordered, cancellationToken))
    {
        string title = $"{exhibit.Label,-18} {exhibit.Caption}";
        await output.WriteLineAsync(title);

        if (!showRows) continue;

        Observation[] visible =
            exhibit.Observations
                .Where(observation => Accepts(exhibit.Projection, observation.Position))
                .OrderByDescending(Priority)
                .ThenBy(observation => observation.Label, StringComparer.Ordinal)
                .ToArray();

        for (int index = 0; index < visible.Length; index++)
        {
            Observation current = visible[index];
            string row =
                $"""
                  {index + 1,2}: {current.Label,-19} ({current.Position.Azimuth,3}°, {current.Position.Altitude,2}°)
                      {Describe(current)}
                """;

            await output.WriteLineAsync(row);
        }

        if (visible is []) await output.WriteLineAsync("  No observations fit this surface.");
    }
}

static async Task WriteScheduleAsync(
    IEnumerable<Exhibit> exhibits,
    IReadOnlyDictionary<View, SessionWindow> windows,
    TextWriter output,
    CancellationToken cancellationToken
)
{
    IEnumerable<(string Label, SessionWindow Window, int Count)> rows =
        from exhibit in exhibits
        join slot in windows on exhibit.Projection equals slot.Key
        let visibleCount = exhibit.Observations.Count(observation => Accepts(exhibit.Projection, observation.Position))
        where visibleCount > 0
        orderby slot.Value.Start ascending, visibleCount descending
        select (exhibit.Label, slot.Value, visibleCount);

    StringBuilder notes = new();
    foreach ((string label, SessionWindow window, int count) in rows)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string duration = window.Duration.TotalMinutes.ToString("0", CultureInfo.InvariantCulture);
        notes.AppendLine($"{label,-18}  {duration,2} min  {count,2} cues");
    }

    await output.WriteAsync(notes.ToString());
}

static async IAsyncEnumerable<T> VisitAsync<T>(
    IEnumerable<T> items,
    [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken
)
{
    foreach (T item in items)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await Task.Yield();
        yield return item;
    }
}

static async Task StageCatalogAsync(
    Exhibit[] exhibits,
    TextWriter output,
    CancellationToken cancellationToken
)
{
    ProjectionCatalog catalog = new();
    IExhibitLookup lookup = catalog;
    List<string> changes = [];

    lookup.Updated += ObserveUpdate;
    catalog.Removed += ObserveRemoval;

    try
    {
        Exhibit[] revisions =
            [
                exhibits[0] with
                {
                    Caption = "Rehearsal under dim lights",
                    Revision = 3,
                    Observations = [..exhibits[0].Observations, new("trial arc", new(119, 31), 6)]
                },
                exhibits[^1] with { Revision = 4, Caption = "Final table markings" }
            ];

        Exhibit[] queue = [..exhibits, ..revisions];
        UpdateOutcome[] outcomes = await catalog.StageAsync(queue.AsStream(cancellationToken), false, cancellationToken);

        foreach (UpdateOutcome outcome in outcomes)
        {
            char marker = outcome.State switch
            {
                UpdateState.Added => '+',
                UpdateState.Replaced => '~',
                UpdateState.Unchanged => '=',
                _ => '!'
            };

            await output.WriteLineAsync($"{marker} {outcome.Revision,2}: {outcome.Reason}");
        }

        if (lookup.TryFind(exhibits[0].Label, out Exhibit? latest) && latest is { Revision: >= 2 })
        {
            await output.WriteLineAsync($"Selected: {latest.Label}, revision {latest.Revision}");
        }

        await catalog.WriteSnapshotAsync(output, cancellationToken);
        _ = catalog.Remove(exhibits[^1].Label, expectedRevision: 4);
    }
    finally
    {
        lookup.Updated -= ObserveUpdate;
        catalog.Removed -= ObserveRemoval;
    }

    foreach (string change in changes) await output.WriteLineAsync(change);

    void ObserveUpdate(Exhibit exhibit) => changes.Add($"Staged {exhibit.Label} with {exhibit.VisibleCount} visible cues.");

    void ObserveRemoval(string label) => changes.Add($"Removed {label} from the display.");
}

static async Task WriteCuratorNotesAsync(
    IReadOnlyList<Exhibit> exhibits,
    TextWriter output,
    CancellationToken cancellationToken
)
{
    (View Projection, string Caption)[] labels =
        [
            (View.Dome, "Overhead canopy"),
            (View.Wall, "Side panel"),
            (View.Table, "Low surface")
        ];

    await output.WriteLineAsync("Surface notes:");
    foreach ((View surface, string caption, int visible) in ExhibitQueries.BySurface(exhibits, labels))
    {
        cancellationToken.ThrowIfCancellationRequested();
        await output.WriteLineAsync($"  {surface,-5} {caption,-17} {visible,2}");
    }

    foreach (Exhibit exhibit in exhibits)
    {
        string cue =
            exhibit.Brightest() is Observation brightest
                ? $"{brightest.Label} [{brightest.Brightness:00}]"
                : "no cue";

        string[] labelsInView =
            exhibit.Observations.Pick(
                static row => row.Label,
                row => Accepts(exhibit.Projection, row.Position)
            );

        string note =
            $$"""
              {
                title: "{{exhibit.Label}}",
                brightest: "{{cue}}",
                visible: "{{string.Join(" / ", labelsInView)}}"
              }
            """;

        await output.WriteLineAsync(note);
    }
}

static async Task WriteWorkshopAsync(TextWriter output,CancellationToken cancellationToken)
{
	Dictionary<string,PanelPiece> pieces = new(StringComparer.Ordinal);
	int number = 0;
	await using PanelWorkshop workshop = new(output,pieces,_ => ++number,"pale stock",30);

	try
	{
		WorkshopBatch batch = await workshop.ProduceAsync(
			[
				new("fan",3,25),
				new("wheel",1,42),
				new("wide hinge",2,21),
				new("lower fold",2,12)
			], cancellationToken);

		var swatches = batch.Finished.Select(piece => new PaperSwatch(piece.Name,
			piece.Band % 2 == 0 ? "fern" : "amber",
			piece.Band,piece.Width)
		{
			Tags = ["cut",$"band-{piece.Band}"]
		}).ToArray();
		SwatchShelf shelf = new(swatches);
		SwatchPage page = await shelf.ReadAsync(
			new SwatchQuery { Sort = SwatchOrder.Width,Reverse = true,Tags = ["cut"] },
			viewerInk: "fern",includeUnmarked: false,cancellationToken);

		foreach (PaperSwatch swatch in page.Rows)
			await output.WriteLineAsync($"{swatch.Name}: {swatch.Width} marks");

		LanternRack rack = new(
			new RackPlan("reed-frame","Paper cuts",[],new Dictionary<string,string>(),page.Rows.Count),
			0);
		rack.Changed += change => output.WriteLine($"{change.Revision}: {change.Note}");
		if (rack.MoveTo(RackMode.Arranging))
		{
			foreach (PaperSwatch swatch in page.Rows)
				rack.AddLantern(new(swatch.Name,new(swatch.Ink,swatch.Width,swatch.Band)));

			rack.LightWhere(lantern => lantern.Lens.FocalLength > 10);
			rack.MoveTo(RackMode.Displaying);
		}

		if (batch.Offcuts is [string first,..])
			await output.WriteLineAsync($"First offcut: {first}");
	}
	catch (ArgumentException error)
	{
		await output.WriteLineAsync(error.Message);
		throw;
	}
}
