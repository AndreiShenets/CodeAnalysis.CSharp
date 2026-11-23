namespace Sample.Project.Exhibits;

internal sealed record CatalogSnapshot(DateTimeOffset CapturedAt, Exhibit[] Exhibits);

internal readonly record struct ScheduleSlot(string Label, SessionWindow Window);

internal enum UpdateState { Rejected, Unchanged, Added, Replaced }

internal readonly record struct UpdateOutcome(UpdateState State, int Revision, string Reason);
