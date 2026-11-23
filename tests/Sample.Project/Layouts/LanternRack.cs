namespace Sample.Project.Layouts;

internal interface IRackView<out T> { T Current { get; } }
internal interface IRackChanges { event Action<RackChange>? Changed; }

internal abstract class NumberedRack<T>(T code, long revision)
{
	protected T Code { get; } = code;
	protected long Revision { get; set; } = revision;
}

internal enum RackMode { Stored, Arranging, Displaying }
internal sealed record RackChange(string Rack, long Revision, string Note);
internal sealed record Lens(string Tint, int FocalLength, int Offset);
internal sealed record Lantern(string Name, Lens Lens, bool Lit = false);

internal sealed record RackPlan(
	string Code,
	string Title,
	IReadOnlyList<Lantern> Lanterns,
	IReadOnlyDictionary<string,string> Notes,
	int Capacity,
	RackMode InitialMode = RackMode.Stored);

internal class LanternRack : NumberedRack<string>,
	IRackView<RackMode>,
	IRackChanges
{
	private protected readonly Dictionary<string,Lantern> Lanterns;
	private protected readonly Dictionary<string,string> Notes;
	private protected readonly Stack<RackMode> Modes;
	private protected readonly List<RackChange> Journal;
	private protected readonly int Capacity;

	private protected string Title;
	private protected int LitCount;
	private protected string? Highlight;

	public event Action<RackChange>? Changed;

	RackMode IRackView<RackMode>.Current => CurrentMode;

	private protected RackMode CurrentMode
	{
		get
		{
			if (Modes.Count == 0)
				throw new InvalidOperationException("The rack has no display mode.");

			return Modes.Peek();
		}
	}

	#region Setup
	internal LanternRack(
		RackPlan plan,
		long revision)
		: base(plan.Code, revision)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(plan.Capacity);
		if (plan.Lanterns.Count > plan.Capacity)
			throw new ArgumentException("The starting lanterns do not fit.",nameof(plan));

		Title = plan.Title;
		Capacity = plan.Capacity;
		Lanterns = plan.Lanterns.ToDictionary(lantern => lantern.Name,StringComparer.Ordinal);
		Notes = new Dictionary<string,string>(plan.Notes,StringComparer.Ordinal);
		Modes = new Stack<RackMode>([plan.InitialMode]);
		Journal = new List<RackChange>();
		foreach (Lantern lantern in plan.Lanterns)
			if (lantern.Lit) LitCount++;
	}
	#endregion

	public virtual bool Rename(string title)
	{
		if (Title == title)
			return false;

		Title = title.Trim();
		Record($"The rack now reads {Title}.");
		return true;
	}

	public (string Title, int Lit, int Total) ReadHeader()
		=> (Title, LitCount, Lanterns.Count);

	public bool AddLantern(Lantern lantern)
	{
		if (Lanterns.Count == Capacity || CurrentMode is RackMode.Displaying)
			return false;

		if (!Lanterns.TryAdd(lantern.Name,lantern))
			return false;

		if (lantern.Lit)
			LitCount++;

		Record($"Placed {lantern.Name} with a {lantern.Lens.Tint} lens.");
		return true;
	}

	public bool RemoveLantern(string name)
	{
		if (CurrentMode == RackMode.Displaying || !Lanterns.Remove(name, out Lantern? removed))
			return false;

		if (removed.Lit) LitCount--;
		if (Highlight == name) Highlight = null;

		Record($"Removed {name}.");
		return true;
	}

	public bool Refocus(string name, int shift, int? length = null)
	{
		if (!Lanterns.TryGetValue(name,out Lantern? lantern))
			return false;

		Lens adjusted = lantern.Lens with
		{
			Offset = checked(lantern.Lens.Offset + shift),
			FocalLength = length ?? lantern.Lens.FocalLength
		};
		if (adjusted == lantern.Lens)
			return true;

		Lanterns[name] = lantern with { Lens = adjusted };
		Record($"Refocused {name} to offset {adjusted.Offset}.");
		return true;
	}

	public int LightWhere(Func<Lantern,bool> select, bool value = true)
	{
		int updated = 0;
		foreach (Lantern lantern in Lanterns.Values.Where(select).ToArray())
		{
			if (lantern.Lit == value)
				continue;

			Lanterns[lantern.Name] = lantern with { Lit = value };
			LitCount += value ? 1 : -1;
			updated++;
		}

		if (updated != 0)
			Record($"Changed {updated} lights in {Title}.");

		return updated;
	}

	public virtual bool MoveTo(RackMode next) =>
		(CurrentMode,next) switch
		{
			(RackMode.Stored, RackMode.Arranging) => PushMode(next),
			(RackMode.Arranging, RackMode.Displaying) when LitCount > 0 => PushMode(next),
			(RackMode.Displaying, RackMode.Arranging) => RestoreMode(next),
			(RackMode.Arranging, RackMode.Stored) => RestoreMode(next),
			_ => false
		};

	public IEnumerable<(string Name, int Focus, string Caption)> DescribeLanterns(bool litOnly)
	{
		var lights =
			from lantern in Lanterns.Values
			where !litOnly || lantern.Lit
			let focus = lantern.Lens.FocalLength + lantern.Lens.Offset
			orderby focus descending, lantern.Name ascending
			select (lantern.Name, focus, Notes.GetValueOrDefault(lantern.Name, lantern.Lens.Tint));

		return lights;
	}

	public bool Mark(string name, string? caption)
	{
		if (!Lanterns.ContainsKey(name))
			return false;

		if (caption is not { Length: > 0 })
			return Notes.Remove(name);

		Notes[name] = caption;
		Highlight = name;
		Record($"Marked {name}: {caption}");
		return true;
	}

	public IReadOnlyList<RackChange> ChangesSince(long revision, int limit)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(limit);
		return Journal.Where(change => change.Revision > revision)
			.Take(limit)
			.ToArray();
	}

	private bool PushMode(RackMode mode)
	{
		Modes.Push(mode);
		Record($"Entered {mode}.");
		return true;
	}

	private bool RestoreMode(RackMode mode)
	{
		if (Modes.Count > 1) Modes.Pop();
		if (Modes.Peek() != mode)
			Modes.Push(mode);

		Record($"Returned to {mode}.");
		return true;
	}

	private void Record(string text)
	{
		RackChange change = new(Code, ++Revision, text);
		Journal.Add(change);
		Changed?.Invoke(change);
	}
}
