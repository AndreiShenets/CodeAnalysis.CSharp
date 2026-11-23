using System.Reflection;
using System.Text.Json.Nodes;

namespace Sample.Project.Layouts;

[AttributeUsage(AttributeTargets.Method)]
internal sealed class LayoutCaseAttribute : Attribute;

internal static class LayoutCases
{
	public static async Task<int> RunAsync(CancellationToken cancellationToken)
	{
		int passed = 0;
		foreach (object group in new object[] { new LabelBoardCases(), new PaperStripCases(), new RoughLayoutCases() })
		{
			foreach (MethodInfo method in group.GetType().GetMethods())
			{
				if (method.GetCustomAttribute<LayoutCaseAttribute>() is null)
					continue;

				cancellationToken.ThrowIfCancellationRequested();
				if (method.Invoke(group, null) is not Task check)
					throw new InvalidOperationException($"{method.Name} did not return a task.");

				await check;
				passed++;
			}
		}

		return passed;
	}
}

internal static class Check
{
	public static Result<T> That<T>(T actual) => new(actual);

	internal readonly record struct Result<T>(T Actual)
	{
		public Task EqualsAsync(T expected)
		{
			Scenarios.ScenarioAssert.Equal(expected, Actual);
			return Task.CompletedTask;
		}

		public Task ContainsAsync(string text)
		{
			Scenarios.ScenarioAssert.Equal(true, Actual is string value && value.Contains(text, StringComparison.Ordinal));
			return Task.CompletedTask;
		}
	}
}

internal enum ReplyState { Placed, Found, Incomplete, Absent }

internal sealed record BoardReply(ReplyState State, JsonObject Value)
{
	public Task<string> ReadTextAsync() => Task.FromResult(Value.ToJsonString());
	public Task<JsonObject> ReadObjectAsync() => Task.FromResult(Value);
}

internal sealed record LabelMark
{
	public required string Glyph { get; init; }
	public int Position { get; init; }
}

internal sealed record BoardLabel
{
	public required string Key { get; init; }
	public required string Caption { get; init; }
	public int Shade { get; init; }
	public LabelMark[] Marks { get; init; } = [];
}

internal sealed class LabelQuery(Func<BoardLabel,bool> predicate, Func<BoardLabel,string> sort, int take)
{
	public Func<BoardLabel,bool> Predicate { get; } = predicate;
	public Func<BoardLabel,string> Sort { get; } = sort;
	public int Take { get; } = take;
}

internal static class LabelJson
{
	public static JsonObject Make(string key, string caption, int shade) => new()
	{
		["key"] = key,
		["caption"] = caption,
		["shade"] = shade
	};

	public static JsonObject Make(BoardLabel label)
	{
		JsonObject value = Make(label.Key, label.Caption, label.Shade);
		value["marks"] = new JsonArray(label.Marks.Select(mark => (JsonNode)new JsonObject
		{
			["glyph"] = mark.Glyph,
			["position"] = mark.Position
		}).ToArray());
		return value;
	}
}

internal sealed class LabelBoard
{
	private readonly Dictionary<string, BoardLabel> _labels = new(StringComparer.OrdinalIgnoreCase);

	public Task<BoardReply> PlaceAsync(BoardLabel label)
	{
		_labels[label.Key] = label;
		return Task.FromResult(new BoardReply(ReplyState.Placed, LabelJson.Make(label)));
	}

	public Task<BoardReply> PlaceAsync(string key, JsonObject payload)
	{
		foreach (string field in new[] { "key", "caption", "shade" })
			if (payload[field] is null)
				return Task.FromResult(new BoardReply(ReplyState.Incomplete, new() { ["missing"] = field }));

		return PlaceAsync(new()
		{
			Key = key,
			Caption = payload["caption"]!.GetValue<string>(),
			Shade = payload["shade"]!.GetValue<int>()
		});
	}

	public Task<BoardReply> ReadAsync(string key) =>
		Task.FromResult(_labels.TryGetValue(key, out BoardLabel? label)
			? new BoardReply(ReplyState.Found, LabelJson.Make(label))
			: new BoardReply(ReplyState.Absent, new()));

	public Task<BoardReply> ListAsync(LabelQuery query)
	{
		JsonNode[] rows = _labels.Values.Where(query.Predicate)
			.OrderBy(query.Sort, StringComparer.Ordinal).Take(query.Take)
			.Select(label => (JsonNode)LabelJson.Make(label)).ToArray();
		return Task.FromResult(new BoardReply(ReplyState.Found, new() { ["labels"] = new JsonArray(rows) }));
	}
}

internal sealed record ReadWindow(string[] Marks, int[] Dots, DateTimeOffset Moment);
internal sealed record StripRequest(string Key, ReadWindow Window);

internal sealed class StripFeed
{
	private readonly Dictionary<string, StripDraft> _drafts = new(StringComparer.Ordinal);

	public StripDraft For(string key) => _drafts[key] = new();

	public async Task<JsonObject> ReadAsync(StripRequest request, CancellationToken cancellationToken)
	{
		StripDraft draft = _drafts[request.Key];
		string contents = await draft.OpenAsync().WaitAsync(cancellationToken);
		return JsonNode.Parse(contents)?.AsObject() ?? throw new InvalidDataException("Expected a paper strip.");
	}

	internal sealed class StripDraft
	{
		private Func<Task<string>> _open = static () => Task.FromResult("{}");
		public IReadOnlyDictionary<string,string> Marks { get; private set; } = new Dictionary<string,string>();
		public string Surface { get; private set; } = "plain";

		public StripDraft WithMarks(Dictionary<string,string> marks)
		{
			Marks = marks;
			return this;
		}

		public void ReadAs(string surface, string contents)
		{
			Surface = surface;
			ReadAs(() => Task.FromResult(contents));
		}

		public void ReadAs(Func<Task<string>> open) => _open = open;
		public Task<string> OpenAsync() => _open();
	}
}
