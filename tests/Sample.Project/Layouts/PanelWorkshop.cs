namespace Sample.Project.Layouts;

internal sealed record PanelInstruction(string Name,int Band,int Width);
internal sealed record PanelPiece(string Name,int Band,int Width,int Number);
internal sealed record WorkshopBatch(IReadOnlyList<PanelPiece> Finished,IReadOnlyList<string> Offcuts);

internal abstract class WorkshopStage<TInstruction,TResult>(TextWriter notes)
{
	protected TextWriter Notes { get; } = notes;
	public abstract Task<TResult> ProduceAsync(TInstruction instruction,CancellationToken cancellationToken);
}

internal sealed class PanelWorkshop : WorkshopStage<IReadOnlyList<PanelInstruction>, WorkshopBatch>, IAsyncDisposable
{
	private readonly Dictionary<string,PanelPiece> _pieces;
	private readonly Func<PanelInstruction,int> _nextNumber;
	private readonly string _paper;
	private readonly int _maximumWidth;

	internal PanelWorkshop(
		TextWriter notes,
		Dictionary<string,PanelPiece> pieces,
		Func<PanelInstruction,int> nextNumber,
		string paper,
		int maximumWidth)
		: base(notes)
	{
		_pieces = pieces;
		_nextNumber = nextNumber;
		_paper = paper;
		_maximumWidth = maximumWidth;
	}

	public override async Task<WorkshopBatch> ProduceAsync(IReadOnlyList<PanelInstruction> instructions,CancellationToken cancellationToken)
	{
		Validate(instructions);

		var grouped = instructions.GroupBy(instruction => instruction.Band)
			.OrderBy(group => group.Key)
			.SelectMany(group => group.OrderBy(instruction => instruction.Name,StringComparer.Ordinal));

		var (finished, offcuts) = await CutPanelsAsync(
			grouped,
			_maximumWidth,
			cancellationToken);

		return new WorkshopBatch(finished,offcuts);
	}

	private static void Validate(IReadOnlyList<PanelInstruction> instructions)
	{
		if (instructions.Count == 0 || instructions.All(instruction => string.IsNullOrWhiteSpace(instruction.Name)))
			throw new ArgumentException(
				"Add at least one named panel " +
				"before making a batch of paper cuts.",
				nameof(instructions));
	}

	private async Task<(List<PanelPiece> completed,List<string> offcuts)> CutPanelsAsync(
		IEnumerable<PanelInstruction> instructions,
		int maximumWidth,
		CancellationToken cancellationToken)
	{
		var completed = new List<PanelPiece>();
		var offcuts = new List<string>();

		foreach (var instruction in instructions)
			try
			{
				cancellationToken.ThrowIfCancellationRequested();
				if (instruction.Width > maximumWidth)
					throw new InvalidDataException(
						$"The {instruction.Name} panel needs {instruction.Width} marks " +
						$"on a {_paper} sheet with only {maximumWidth} available.");

				var piece = new PanelPiece(
					instruction.Name.Trim(),
					instruction.Band,
					instruction.Width,
					_nextNumber(instruction));

				_pieces[piece.Name] = piece;
				completed.Add(piece);
				await Notes.WriteLineAsync($"Cut {piece.Name} on band {piece.Band}.");
			}
			catch (InvalidDataException error)
			{
				await Notes.WriteLineAsync(error.Message);
				offcuts.Add(instruction.Name);
			}

		return (completed,offcuts);
	}

	public ValueTask DisposeAsync() => new(Notes.FlushAsync());
}
