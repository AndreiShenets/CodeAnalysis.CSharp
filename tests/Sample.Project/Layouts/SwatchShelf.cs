namespace Sample.Project.Layouts;

internal sealed record PaperSwatch(string Name, string Ink, int Band, int Width)
{
    public string[] Tags { get; init; } = [];
}

internal enum SwatchOrder { Name, Width, Band }

internal sealed class SwatchQuery
{
    public string? Ink { get; init; }
    public int? Band { get; init; }
    public int? MinimumWidth { get; init; }
    public IReadOnlyList<string>? Tags { get; init; }
    public string? NamePart { get; init; }
    public int Skip { get; init; }
    public int Take { get; set; } = 12;
    public SwatchOrder Sort { get; init; }
    public bool Reverse { get; init; }
}

internal sealed record SwatchPage(IReadOnlyList<PaperSwatch> Rows, int Available);

internal readonly record struct SwatchFilter(Func<PaperSwatch,bool> Matches)
{
    public static SwatchFilter All => new(_ => true);

    public static SwatchFilter operator &(SwatchFilter left, SwatchFilter right) =>
        new(row => left.Matches(row) && right.Matches(row));

    public static SwatchFilter operator |(SwatchFilter left, SwatchFilter right) =>
        new(row => left.Matches(row) || right.Matches(row));
}

internal sealed class SwatchShelf(IReadOnlyList<PaperSwatch> rows)
{
	private const int PageLimit = 32;

	public async Task<SwatchPage> ReadAsync(
		SwatchQuery query,
		string viewerInk,
		bool includeUnmarked,
		CancellationToken cancellationToken)
	{
		var filter = BuildFilter(
			query,
			viewerInk,
			includeUnmarked);

		if (query.Take > PageLimit)
			query.Take = PageLimit;

		var all = await FindAsync(
			filter,
			new PageSlice
			{
				Sort = MakeSort(query.Sort, query.Reverse),
				Skip = query.Skip,
				Take = query.Take
			},
			cancellationToken);

		var available = rows.Count(filter.Matches);

		return new SwatchPage(all, available);
	}

	private Task<PaperSwatch[]> FindAsync(
		SwatchFilter filter,
		PageSlice slice,
		CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		return Task.FromResult(slice.Sort(rows.Where(filter.Matches)).Skip(slice.Skip).Take(slice.Take).ToArray());
	}

	private static SwatchFilter BuildFilter(
		SwatchQuery query,
		string viewerInk,
		bool includeUnmarked)
	{
		var filter = SwatchFilter.All;

		AddInkFilter(query.Ink,viewerInk,includeUnmarked,ref filter);
		AddTagFilter(
			query.Tags,
			query.Band,
			ref filter);
		AddWidthFilter(query.MinimumWidth, ref filter);
		AddCaptionFilter(query.NamePart,ref filter);

		return filter;
	}

	private static Func<IEnumerable<PaperSwatch>,IEnumerable<PaperSwatch>> MakeSort(SwatchOrder sort, bool reverse)
	{
		Func<IEnumerable<PaperSwatch>,IEnumerable<PaperSwatch>> sorted;
		switch (sort)
		{
			case SwatchOrder.Width:
				sorted = reverse
					? source => source.OrderByDescending(row => row.Width)
					: source => source.OrderBy(row => row.Width);
				break;

			case SwatchOrder.Band:
				sorted = reverse
					? source => source.OrderByDescending(row => row.Band)
					: source => source.OrderBy(row => row.Band);
				break;

			default:
				sorted = reverse
					? source => source.OrderByDescending(row => row.Name,StringComparer.OrdinalIgnoreCase)
					: source => source.OrderBy(row => row.Name,StringComparer.OrdinalIgnoreCase);
				break;
		}

		return sorted;
	}

	private static void AddInkFilter(
		string? ink,
		string viewerInk,
		bool includeUnmarked,
		ref SwatchFilter filter)
	{
		var known = new SwatchFilter(row => row.Ink.Length != 0);
		var selected = new SwatchFilter(row => row.Ink == (ink ?? viewerInk));
		if (!includeUnmarked)
		{
			filter &= known
			          & selected;
			return;
		}

		filter &= new SwatchFilter(row => row.Ink.Length == 0)
		          | selected;
	}

	private static void AddTagFilter(
		IReadOnlyList<string>? tags,
		int? band,
		ref SwatchFilter filter)
	{
		if (tags is { Count: > 0 })
			filter &= new SwatchFilter(row => row.Tags.Any(tag => tags.Contains(tag,StringComparer.OrdinalIgnoreCase)));

		if (band is int level)
			filter &= new SwatchFilter(row => row.Band == level);
	}

	private static void AddWidthFilter(int? width, ref SwatchFilter filter)
	{
		if (width is not > 0)
			return;

		filter &= new SwatchFilter(row => row.Width >= width.Value);
	}

	private static void AddCaptionFilter(string? text,ref SwatchFilter filter)
	{
		if (string.IsNullOrWhiteSpace(text))
			return;

		filter &= new SwatchFilter(row => row.Name.Contains(text.Trim(),StringComparison.OrdinalIgnoreCase));
	}

	private sealed record PageSlice
	{
		public required Func<IEnumerable<PaperSwatch>,IEnumerable<PaperSwatch>> Sort { get; init; }
		public int Skip { get; init; }
		public int Take { get; init; }
	}
}
