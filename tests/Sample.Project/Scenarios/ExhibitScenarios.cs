using System.Runtime.CompilerServices;
using Sample.Project.Syntax;
using Sample.Project.Syntax.Labels;
using static Sample.Project.Scenarios.ScenarioAssert;

namespace Sample.Project.Scenarios;

internal static class ExhibitScenarios
{
    private static readonly TimeProvider Clock = new DisplayClock(new DateTimeOffset(2042, 4, 3, 12, 0, 0, TimeSpan.Zero));

    public static async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        Action[] immediate =
            [
                ProjectionScenarios.TableIncludesUpperBoundary,
                ProjectionScenarios.WallExcludesSideCue,
                ProjectionScenarios.OverheadCueWinsOverNote,
                StagingNormalizesTextAndBrightness,
                StagingKeepsAUsefulNote,
                StagingAnEquivalentExhibitDoesNotRaiseAnEvent,
                ReplacingAnExhibitRaisesTheNewRevision,
                OlderRevisionIsRejected,
                ExplicitOverrideAllowsOlderRevision,
                RemovingUsesTheExpectedRevision,
                EmptyLabelIsRejected,
                SnapshotKeepsItsOwnOrdering,
                VisibleCuesRespectAllThreeFilters,
                SummaryOmitsExhibitsWithoutCues,
                ScheduleStopsBeforeAWindowWouldOverflow,
                ScheduleOrdersExhibitsByLabel,
                QueryCombinesSurfacesAndPreservesFallbackCaption,
                LookupIsCaseInsensitive,
                WithExpressionLeavesTheOriginalCueUnchanged,
                CaptionsCanBeRenderedThroughAnInterface,
                ReadingABandKeepsItsOwnBuffer,
                ReadingAnEmbeddedTemplateKeepsLiteralSpacing,
                BadBandLinesReportPartialProgress,
                PalettesCopyBothInputs,
                SlicesPreserveMiddleBands,
                RemovingAListenerStopsSubsequentNotices,
                LabelsUseGuardedFallbacks,
                EmptyCalibrationHasNoLimits,
                MarkersStopAtTheRequestedEdge
            ];

        Func<CancellationToken, Task>[] asynchronous =
            [
                StagingAnAsyncSequenceKeepsInputOrder,
                PartialStreamFailureDoesNotDropEarlierExhibits,
                CancellationStopsAStagingSequence,
                SnapshotUsesInvariantAlignment
            ];

        foreach (Action run in immediate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            run();
        }

        foreach (Func<CancellationToken, Task> run in asynchronous)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await run(cancellationToken);
        }

        return immediate.Length + asynchronous.Length;
    }

    [Scenario("Staging normalizes text and brightness", Group = "catalog")]
    private static void StagingNormalizesTextAndBrightness()
    {
        ProjectionCatalog catalog = NewCatalog();

        Exhibit incoming =
            new ExhibitDraft("  vellum arc  ")
                .WithCaption("  Small arc  ")
                .Add("  upper shard  ", 72, 22, 14, "  ")
                .Add("  ", 90, 12, 4)
                .Add("  lower shard ", 44, 18, -3)
                .Build();

        UpdateOutcome outcome = catalog.Stage(incoming);

        Exhibit stored = catalog["vellum arc"] ?? throw new InvalidOperationException("No exhibit was staged.");
        Equal(UpdateState.Added, outcome.State);
        Equal("Small arc", stored.Caption);
        Sequence<string>(["upper shard", "lower shard"], stored.Observations.Select(cue => cue.Label));
        Sequence<int>([10, 0], stored.Observations.Select(cue => cue.Brightness));
        Equal(null, stored.Observations[0].Note);
    }

    [Scenario("A nonempty note survives normalization")]
    private static void StagingKeepsAUsefulNote()
    {
        ProjectionCatalog catalog = NewCatalog();
        Exhibit draft =
            new ExhibitDraft("reed loop")
                .On(Projection.Wall)
                .Add("outer bend", 100, 26, 2, "  align to left  ")
                .Build();

        _ = catalog.Stage(draft);

        Observation observation = catalog["reed loop"]!.Observations.Single();
        Equal("align to left", observation.Note);
        Equal("align to left", ProjectionRules.Describe(observation));
    }

    [Scenario("Repeating the same exhibit raises no event")]
    private static void StagingAnEquivalentExhibitDoesNotRaiseAnEvent()
    {
        ProjectionCatalog catalog = NewCatalog();
        IExhibitLookup lookup = catalog;
        Exhibit start = new ExhibitDraft("ochre fan").Add("ridge", 113, 24, 4).Build();
        UpdateOutcome first = catalog.Stage(start);
        List<string> updates = [];

        lookup.Updated += exhibit => updates.Add(exhibit.Label);
        UpdateOutcome again = catalog.Stage(start with { Observations = [..start.Observations] });

        Equal(UpdateState.Added, first.State);
        Equal(UpdateState.Unchanged, again.State);
        Equal(0, updates.Count);
    }

    [Scenario("Replacing an exhibit reports the revision that was staged")]
    private static void ReplacingAnExhibitRaisesTheNewRevision()
    {
        Exhibit original = new ExhibitDraft("flax band").Add("east pin", 86, 27, 3).AtRevision(1).Build();
        ProjectionCatalog catalog = NewCatalog(original);
        IExhibitLookup lookup = catalog;
        List<int> observedRevisions = [];
        Action<Exhibit> onUpdate = (Exhibit exhibit) => observedRevisions.Add(exhibit.Revision);

        lookup.Updated += onUpdate;
        UpdateOutcome first = catalog.Stage(original with { Revision = 2, Caption = "Second pass" });
        lookup.Updated -= onUpdate;
        UpdateOutcome second = catalog.Stage(original with { Revision = 3, Caption = "Third pass" });

        Equal(UpdateState.Replaced, first.State);
        Equal(UpdateState.Replaced, second.State);
        Sequence<int>([2], observedRevisions);
        Equal("Third pass", catalog["flax band"]?.Caption);
    }

    [Scenario("An old revision cannot overwrite a newer one")]
    private static void OlderRevisionIsRejected()
    {
        Exhibit current = new ExhibitDraft("chalk ladder").AtRevision(4).Build();
        ProjectionCatalog catalog = NewCatalog(current);

        UpdateOutcome rejected = catalog.Stage(current with { Revision = 1, Caption = "Old rehearsal" });

        Equal(new UpdateOutcome(UpdateState.Rejected, 4, "A newer revision is already staged."), rejected);
        Equal(current.Caption, catalog["chalk ladder"]?.Caption);
    }

    [Scenario("A caller can explicitly restore a previous revision")]
    private static void ExplicitOverrideAllowsOlderRevision()
    {
        Exhibit current = new ExhibitDraft("rose lattice").AtRevision(6).Build();
        ProjectionCatalog catalog = NewCatalog(current);

        UpdateOutcome outcome =
            catalog.Stage(
                current with { Revision = 2, Caption = "Archived drawing" },
                acceptOlderRevision: true
            );

        Equal(UpdateState.Replaced, outcome.State);
        Equal(2, outcome.Revision);
        Equal("Archived drawing", catalog["rose lattice"]?.Caption);
    }

    [Scenario("Removal is conditional on the staged revision")]
    private static void RemovingUsesTheExpectedRevision()
    {
        Exhibit original = new ExhibitDraft("wool horizon").AtRevision(3).Build();
        ProjectionCatalog catalog = NewCatalog(original);
        List<string> removed = [];
        catalog.Removed += removed.Add;

        bool removedEarly = catalog.Remove(original.Label, expectedRevision: 2);
        bool removedCurrent = catalog.Remove(original.Label, expectedRevision: 3);

        Equal(false, removedEarly);
        Equal(true, removedCurrent);
        Equal(null, catalog[original.Label]);
        Sequence<string>([original.Label], removed);
    }

    [Scenario("Whitespace does not create an empty catalog entry")]
    private static void EmptyLabelIsRejected()
    {
        ProjectionCatalog catalog = NewCatalog();
        Exhibit emptyLabel = new(" \t", Projection.Dome, []);

        UpdateOutcome outcome = catalog.Stage(emptyLabel);

        Equal(UpdateState.Rejected, outcome.State);
        Equal(0, catalog.Snapshot().Exhibits.Length);
    }

    [Scenario("Snapshots retain a stable order and capture time")]
    private static void SnapshotKeepsItsOwnOrdering()
    {
        Exhibit late = new ExhibitDraft("wheat curve").Build();
        Exhibit early = new ExhibitDraft("amber stripe").Build();
        ProjectionCatalog catalog = NewCatalog(late, early);

        CatalogSnapshot before = catalog.Snapshot();
        _ = catalog.Remove(early.Label);
        CatalogSnapshot after = catalog.Snapshot();

        Equal(Clock.GetUtcNow(), before.CapturedAt);
        Sequence<string>([early.Label, late.Label], before.Exhibits.Select(exhibit => exhibit.Label));
        Sequence<string>([late.Label], after.Exhibits.Select(exhibit => exhibit.Label));
    }

    [Scenario("Surface, brightness, and a caller predicate all restrict visibility")]
    private static void VisibleCuesRespectAllThreeFilters()
    {
        Exhibit atWall =
            new ExhibitDraft("charcoal lines")
                .On(Projection.Wall)
                .Add("main pin", 90, 42, 8)
                .Add("side pin", 160, 38, 9)
                .Add("low pin", 85, 24, 3)
                .Add("painted triangle", 92, 48, 7)
                .Build();

        Exhibit atTable = new ExhibitDraft("tidal sketch").On(Projection.Table).Add("paper pin", 81, 19, 9).Build();
        ProjectionCatalog catalog = NewCatalog(atWall, atTable);

        IReadOnlyList<Observation> rows =
            catalog.FindVisible(
                Projection.Wall,
                minimumBrightness: 5,
                filter: static cue => cue.Label.EndsWith("pin", StringComparison.Ordinal)
            );

        Sequence<string>(["main pin"], rows.Select(row => row.Label));
    }

    [Scenario("The summary omits a display with no visible cues")]
    private static void SummaryOmitsExhibitsWithoutCues()
    {
        Exhibit visible = new ExhibitDraft("brass notch").On(Projection.Table).Add("inner edge", 51, 22, 5).Build();
        Exhibit hidden = new ExhibitDraft("clay notch").On(Projection.Table).Add("upper edge", 58, 48, 8).Build();
        ProjectionCatalog catalog = NewCatalog(visible, hidden);

        (string Caption, int Count)[] rows = catalog.Summarize(Projection.Table).ToArray();

        Equal(("brass notch", 1), rows.Single());
    }

    [Scenario("A session that cannot fit is not scheduled")]
    private static void ScheduleStopsBeforeAWindowWouldOverflow()
    {
        Exhibit first = new ExhibitDraft("alder wheel").Add("a", 55, 22, 2).Build();
        Exhibit second = new ExhibitDraft("beech wheel").Add("b", 78, 42, 6).Build();
        ProjectionCatalog catalog = NewCatalog(first, second);

        ScheduleSlot slot = catalog.Schedule(firstMinute: 4, lastMinute: 11).Single();

        Equal(first.Label, slot.Label);
        Equal(TimeSpan.FromMinutes(4), slot.Window.Start);
        Equal(TimeSpan.FromMinutes(9), slot.Window.End);
        Equal(0, catalog.Schedule(4, 4).Count());
    }

    [Scenario("Slots use stable alphabetical order regardless of insertion order")]
    private static void ScheduleOrdersExhibitsByLabel()
    {
        Exhibit[] unsorted =
            [
                new ExhibitDraft("linen").Build(),
                new ExhibitDraft("fennel").Build(),
                new ExhibitDraft("fig").Build()
            ];

        ScheduleSlot[] schedule = NewCatalog(unsorted).Schedule(0, 8).ToArray();

        Sequence<string>(["fennel", "fig", "linen"], schedule.Select(slot => slot.Label));
        Sequence<int>([0, 2, 4], schedule.Select(slot => (int)slot.Window.Start.TotalMinutes));
    }

    [Scenario("Unlisted surfaces still get a summary")]
    private static void QueryCombinesSurfacesAndPreservesFallbackCaption()
    {
        Exhibit[] exhibits =
            [
                new ExhibitDraft("dome foil").On(Projection.Dome).Add("edge", 96, 38, 3).Build(),
                new ExhibitDraft("wall foil").On(Projection.Wall).Add("crease", 93, 24, 7).Build(),
                new ExhibitDraft("paper wall").On(Projection.Wall).Add("crease", 83, 34, 8).Build()
            ];

        (Projection Projection, string Caption, int Visible)[] rows =
            ExhibitQueries.BySurface(exhibits, [(Projection.Wall, "panel")]).ToArray();

        Sequence<(Projection, string, int)>([(Projection.Wall, "panel", 2), (Projection.Dome, "unlisted", 1)], rows);
    }

    [Scenario("Label lookup ignores display casing")]
    private static void LookupIsCaseInsensitive()
    {
        Exhibit exhibit = new ExhibitDraft("Wide Oval").Build();
        IExhibitLookup lookup = NewCatalog(exhibit);

        bool found = lookup.TryFind("wide oval", out Exhibit? match);

        Equal(true, found);
        Equal(exhibit, match);
    }

    [Scenario("Changing a cue in a revision does not modify the source cue")]
    private static void WithExpressionLeavesTheOriginalCueUnchanged()
    {
        Observation original = new("halo", new(60, 24), 3) { Note = "glance" };

        Observation altered = original with { Position=original.Position with { Altitude=38 }, Brightness=6 };

        Equal(24, original.Position.Altitude);
        Equal(new Observation("halo", new(60, 38), 6) { Note = "glance" }, altered);
    }

    [Scenario("A folded caption renders the two sides in order", Group = "labels")]
    private static void CaptionsCanBeRenderedThroughAnInterface()
    {
        ILabelSource<string>[] sources =
            [
                new LabelStrip("notched oval"),
                new FoldedLabel("near crease", "far crease")
            ];

        LabelConverter<ILabelSource<string>, string> render =
            static (source, suffix) => $"{source.GetLabel()} [{suffix}]";

        string[] labels = sources.Select(source => render(source, "matte")).ToArray();

        Sequence<string>(["strip:notched oval [matte]", "fold near crease far crease [matte]"], labels);
    }

    [Scenario("Band readings do not carry the previous call's buffer")]
    private static void ReadingABandKeepsItsOwnBuffer()
    {
        int first = ProjectionBuffers.ReadBand(first: 7, last: 2);
        int second = ProjectionBuffers.ReadBand(first: -1, last: 3);

        Equal(11, first);
        Equal(4, second);
        Equal(10, ProjectionBuffers.Apply(7));
    }

    [Scenario("Template rendering preserves the raw and verbatim text")]
    private static void ReadingAnEmbeddedTemplateKeepsLiteralSpacing()
    {
        string text = ProjectionShapes.ReadTemplate("dash", 10);

        string expected = """
            cue:a \ b | \dash level   0A:end
            """;

        Equal(expected, text);
    }

    [Scenario("Reading malformed lines reports the progress made before the error")]
    private static void BadBandLinesReportPartialProgress()
    {
        const string input = """
            3

            5
            smudge
            12
            end
            """;

        List<string> messages = [];

        int parsed = ProjectionFlow.ReadBands(input, messages.Add);

        Equal(8, parsed);
        Sequence<string>(
            ["Skipped a line after 8 units.", "Finished reading the display bands."],
            messages
        );
    }

    [Scenario("A palette copies the supplied buffers instead of retaining the arrays")]
    private static void PalettesCopyBothInputs()
    {
        int[] first = [1, 3];
        int[] last = [4, 6];

        IReadOnlyDictionary<string, List<int>> palettes = ProjectionShapes.Palettes(first, last);
        first[0] = 100;
        last[^1] = 200;

        Sequence<int>([1, 3, 7, 9], palettes["inner"]);
        Sequence<int>([-2, 4, 6, 8, 13], palettes["outer"]);
    }

    [Scenario("Slicing retains the outer bands and mirrors the interior")]
    private static void SlicesPreserveMiddleBands()
    {
        int[] bands = [0, 3, 5, 8];

        int[] combined = ProjectionArithmetic.SliceBands(bands);

        Sequence<int>([0, 3, 5, 3, 5, 8], combined);
        Sequence<int>([], ProjectionArithmetic.SliceBands([-3, 7]));
    }

    [Scenario("Removing a listener leaves another listener subscribed", Group = "catalog")]
    private static void RemovingAListenerStopsSubsequentNotices()
    {
        IExhibitLookup lookup = NewCatalog();
        ProjectionCatalog catalog = (ProjectionCatalog)lookup;
        List<string> first = [];
        List<string> second = [];

        Action<Exhibit> onFirst = exhibit => first.Add(exhibit.Label);
        Action<Exhibit> onSecond = exhibit => second.Add(exhibit.Label);
        lookup.Updated += onFirst;
        lookup.Updated += onSecond;

        _ = catalog.Stage(new ExhibitDraft("willow square").Build());
        lookup.Updated -= onFirst;
        _ = catalog.Stage(new ExhibitDraft("frost square").Build());

        Sequence<string>(["willow square"], first);
        Sequence<string>(["willow square", "frost square"], second);
    }

    [Scenario("A guarded cue can fall back to a generic label")]
    private static void LabelsUseGuardedFallbacks()
    {
        (object? Cue, bool AllowShortLabels, string Label)[] cases =
            [
                (1, false, "no brightness"),
                (4, false, "brightness 4"),
                ("  seam  ", true, "seam"),
                ("a", true, "blank cue"),
                ("long but hidden", false, "unavailable"),
                (null, false, "unavailable")
            ];

        foreach (var (cue, allowShortLabels, expected) in cases)
        {
            Equal(expected, ProjectionFlow.DescribeCue(cue, allowShortLabels));
        }
    }

    [Scenario("An empty calibration has no lower or upper limit")]
    private static void EmptyCalibrationHasNoLimits()
    {
        (int? Minimum, int? Maximum) empty = ProjectionShapes.Limits<int>([]);
        (int? Minimum, int? Maximum) several = ProjectionShapes.Limits([10, 4, 3, 8]);

        Equal(((int?)null, (int?)null), empty);
        Equal(((int?)3, (int?)10), several);
    }

    [Scenario("Markers fit only inside the requested calibration band")]
    private static void MarkersStopAtTheRequestedEdge()
    {
        IEnumerable<int> markers = ProjectionFlow.Markers(lower: 9, upper: 20);
        IEnumerable<int> none = ProjectionFlow.Markers(lower: 16, upper: 15);

        Sequence<int>([9, 14, 19], markers);
        Sequence<int>([], none);
        Equal(9, ProjectionArithmetic.ReadCenter(((11, 3), 2)));
    }

    [Scenario("Asynchronous staging preserves arrival order", Group = "streams")]
    private static async Task StagingAnAsyncSequenceKeepsInputOrder(CancellationToken cancellationToken)
    {
        ProjectionCatalog catalog = NewCatalog();
        Exhibit[] input =
            [
                new ExhibitDraft("spun blue").AtRevision(2).Build(),
                new ExhibitDraft("spun grey").AtRevision(6).Build(),
                new ExhibitDraft("spun gold").AtRevision(3).Build()
            ];

        UpdateOutcome[] outcomes =
            await catalog.StageAsync(input.AsStream(cancellationToken), acceptOlderRevision: false, cancellationToken);

        Sequence<int>([2, 6, 3], outcomes.Select(outcome => outcome.Revision));
        Equal(true, outcomes.All(static outcome => outcome.State == UpdateState.Added));
    }

    [Scenario("A stream failure does not roll back previous exhibits", Group = "streams")]
    private static async Task PartialStreamFailureDoesNotDropEarlierExhibits(CancellationToken cancellationToken)
    {
        ProjectionCatalog catalog = NewCatalog();
        Exhibit delivered = new ExhibitDraft("slate radius").AtRevision(2).Build();

        await ThrowsAsync<InvalidDataException>(() => catalog.StageAsync(Interrupted(), false, cancellationToken));

        Equal(delivered.Label, catalog.Snapshot().Exhibits.Single().Label);

        async IAsyncEnumerable<Exhibit> Interrupted([EnumeratorCancellation] CancellationToken token = default)
        {
            yield return delivered;
            await Task.Yield();
            token.ThrowIfCancellationRequested();
            throw new InvalidDataException("There are no more paper panels in the batch.");
        }
    }

    [Scenario("A canceled stream does not stage additional exhibits", Group = "streams")]
    private static async Task CancellationStopsAStagingSequence(CancellationToken cancellationToken)
    {
        using CancellationTokenSource source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        ProjectionCatalog catalog = NewCatalog();
        Exhibit first = new ExhibitDraft("linen speckle").Build();
        Exhibit second = new ExhibitDraft("paper speckle").Build();

        await ThrowsAsync<OperationCanceledException>(
            async () => await catalog.StageAsync(InterruptAfterFirst(), false, source.Token)
        );

        Sequence<string>([first.Label], catalog.Snapshot().Exhibits.Select(exhibit => exhibit.Label));

        async IAsyncEnumerable<Exhibit> InterruptAfterFirst()
        {
            yield return first;
            await source.CancelAsync();
            yield return second;
        }
    }

    [Scenario("The text snapshot aligns columns without using the local culture")]
    private static async Task SnapshotUsesInvariantAlignment(CancellationToken cancellationToken)
    {
        using StringWriter writer = new(CultureInfo.InvariantCulture) { NewLine = "\n" };
        ProjectionCatalog catalog = NewCatalog(new ExhibitDraft("reed").On(Projection.Wall).Add("seam", 88, 34, 8).Build());

        await catalog.WriteSnapshotAsync(writer, cancellationToken);

        string expected =
            """
            reed               Wall   (1 cues)
                        seam:  88 / 34

            """;

        Equal(expected, writer.ToString());
    }

    private static ProjectionCatalog NewCatalog(params Exhibit[] exhibits) => new(exhibits, Clock);

    private sealed class DisplayClock(DateTimeOffset capturedAt) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => capturedAt;
    }
}
