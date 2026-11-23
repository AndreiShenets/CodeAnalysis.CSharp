using System.Text.Json.Nodes;

namespace Sample.Project.Layouts;

// The inconsistent layout in these cases is part of the formatter input.
internal sealed class RoughLayoutCases
{
	[LayoutCase]
	public async Task A_builder_callback_applies_the_paper_settings_in_order()
	{
		FoldoutBuilder builder = new("umber");
		builder.Settings.AddPaperLayers(builder.Palette, cfg =>
		{
			cfg.AddGuide<LabelMark>();
			cfg.SetBacking("linen");
			cfg.UseMatteFinish();
			cfg.IncludeEdgeMarks();
		});

		Scenarios.ScenarioAssert.Sequence<string>(
			["umber", "guide:LabelMark", "backing:linen", "matte", "edge marks"],
			builder.Settings.Layers
		);
		await Check.That(builder.Settings.Layers.Count).EqualsAsync(5);
	}

	private sealed class FoldoutBuilder(string palette)
	{
		public string Palette { get; } = palette;
		public PaperSettings Settings { get; } = new();
	}

	private sealed class PaperSettings
	{
		private readonly List<string> _layers = [];
		public IReadOnlyList<string> Layers => _layers;

		public void AddPaperLayers(string palette, Action<PaperSettings> configure)
		{
			_layers.Add(palette);
			configure(this);
		}

		public void AddGuide<T>() => _layers.Add($"guide:{typeof(T).Name}");
		public void SetBacking(string backing) => _layers.Add($"backing:{backing}");
		public void UseMatteFinish() => _layers.Add("matte");
		public void IncludeEdgeMarks() => _layers.Add("edge marks");
	}

	[LayoutCase]
	public async Task A_label_can_be_placed_read_and_checked_without_losing_its_marks()
    { LabelBoard board = new(); string key = "double-fold";
		BoardReply placed = await board.PlaceAsync(new BoardLabel
		{Key=key, Caption="Double fold",
			Shade=4, Marks=[new LabelMark {Glyph="crease",Position=2},new LabelMark
		{ Glyph = "rim", Position = 5 }]});
		if (placed.State != ReplyState.Placed) { throw new InvalidOperationException("The fold was not placed."); }
		BoardReply found=await board.ReadAsync(
		key); JsonObject value = await found.ReadObjectAsync();
            await Check.That(value["marks"]?.AsArray().Count).EqualsAsync(2);
		await Check.That(Describe(value, includeMarks:true,
			fallback:"plain sheet")).EqualsAsync("Double fold: crease, rim"); }

	private static string Describe(JsonObject value,
	bool includeMarks, string fallback)
	{ string caption=value["caption"]?.GetValue<string>() ?? fallback;
		if (!includeMarks || value["marks"] is not JsonArray marks) return caption;
		List<string> labels = []; foreach(JsonNode? mark in marks) {
		if(mark?["glyph"]?.GetValue<string>() is { Length: > 0 } text) labels.Add(text);
		}
	return labels.Count == 0 ? caption : $"{caption}: {string.Join(", ", labels)}"; }

	[LayoutCase]
	public async Task A_fluent_pipeline_groups_labels_and_uses_a_callback_to_choose_the_summary()
	{
		BoardLabel[] labels = [new() {Key="reed",Caption="Reed strip",Shade=4,Marks=[new(){ Glyph="tick",Position=3 }]},
			new() {Key="shell",Caption="Shell strip",Shade=8}, new() { Key="torn",Caption="Torn strip",Shade=0 },
		new() {Key="stone",Caption="Stone strip",Shade=5,Marks=[new(){Glyph="ring",Position=7}]}];

		string[] summaries = labels.Where(label => { if(label.Shade < 4) return false;
	            return label.Caption.EndsWith("strip",StringComparison.Ordinal); })
		.Select((label,index) =>
		{ string tint = label.Shade >= 7 ? "deep" : "pale";
		return (label.Caption,tint, FirstMark:label.Marks.FirstOrDefault()?.Glyph, Index:index); }) .GroupBy(row=>row.tint)
			.Select(group => Summarize(group.Key,group.Select(row=>row.Caption),
				(title,captions) => { string names=string.Join(" / ",captions);
					return names.Length == 0 ? title : $"{title}: {names}"; }))
		.OrderBy(summary => summary,StringComparer.Ordinal).ToArray();

		await Check.That(summaries.Length).EqualsAsync(2);
		await Check.That(summaries[0]).EqualsAsync("deep: Shell strip");
		await Check.That(summaries[1]).EqualsAsync("pale: Reed strip / Stone strip");
	}

	private static TResult Summarize<TResult>(string title,IEnumerable<string> captions,
		Func<string,string[],TResult> render) => render(title,captions.ToArray());

	[LayoutCase]
	public async Task Nested_callbacks_keep_the_first_drawings_even_when_a_collection_is_empty()
	{
		JsonObject[] cards = [new(){["title"]="Linen",["cuts"]=new JsonArray(4,2,7)}, new(){["title"]="Rush",["cuts"]=new JsonArray()},
			new(){["title"]="Flax",["cuts"]=new JsonArray(3,8,1)}];
		Task<JsonObject>[] tasks = cards.Select(async (card,index) => { await Task.Yield();
			JsonArray cuts = card["cuts"]!.AsArray(); int[] highCuts=cuts.Select(cut=>cut!.GetValue<int>())
            .Where(value => { return value > 2 &&
				value <= 7; }).OrderByDescending(value=>value).ToArray();
			return new JsonObject { ["title"]=card["title"]?.DeepClone(), ["position"] = index,
				["kept"]=new JsonArray(highCuts.Select(value => (JsonNode?)JsonValue.Create(value)).ToArray()) }; })
			.ToArray();
		JsonObject[] result=await Task.WhenAll(tasks);
		JsonObject[] nonempty = result.Where(card => card["kept"]!.AsArray().Any(
			cut => cut is not null && cut.GetValue<int>() >= 3)).OrderBy(card=>card["position"]!.GetValue<int>()).ToArray();
		await Check.That(nonempty.Length).EqualsAsync(2); await Check.That(nonempty[0]["kept"]?[0]?.GetValue<int>()).EqualsAsync(7);
	}

	[LayoutCase]
	public async Task A_large_foldout_payload_survives_a_json_round_trip()
	{
		JsonObject foldout = BuildFoldout("reed and linen",14);
		string text=foldout.ToJsonString(); JsonObject copy = JsonNode.Parse(text)!.AsObject();
		await Check.That(copy["title"]?.GetValue<string>()).EqualsAsync("reed and linen");
		await Check.That(copy["leaves"]?.AsArray().Count).EqualsAsync(6);
		await Check.That(copy["leaves"]?[4]?["layers"]?[0]?["ink"]?.GetValue<string>()).EqualsAsync("plum");
		await Check.That(copy["registration"]?["rails"]?[1]?["active"]?.GetValue<bool>()).EqualsAsync(false);
		await Check.That(copy["markIndex"]?[2]?["position"]?.GetValue<int>()).EqualsAsync(18);
	}

	private static JsonObject BuildFoldout(string title,int width)
	{
		return new JsonObject { ["title"]=title, ["edition"]="paper rehearsal",["leafWidth"] = width,
		["registration"]=new JsonObject
			{
				["origin"]=new JsonObject { ["left"]=1,["top"]=2 }, ["units"]="tick",
			["rails"] = new JsonArray(new JsonObject { ["edge"]="upper",["active"]=true,["stops"]=new JsonArray(1,3,7,9) },
				new JsonObject
				{ ["edge"] = "lower", ["active"]=false,
					["stops"] = new JsonArray(2, 4, 6, 8), ["notes"] = new JsonArray("light pressure","leave a spare fold") }),
			["dryRun"]=true
			},
			["leaves"] = new JsonArray(
		new JsonObject { ["key"]="left-guard", ["caption"]="The first half of the paper fan",["tags"]=new JsonArray("front","crease","dull"),
			["layers"]=new JsonArray(new JsonObject { ["ink"]="slate",["weight"] = 2,["range"]=new JsonArray(0,3) },new JsonObject
			{ ["ink"]="ash",["weight"]=1, ["range"]=new JsonArray(4,7) }),
			["bounds"]= new JsonObject { ["left"]=0,["right"]=4,["height"]=6 } },
				new JsonObject
				{
					["key"] = "left-fold", ["caption"]="Inner turn",
					["layers"] = new JsonArray(
						new JsonObject { ["ink"] = "saffron", ["range"] = new JsonArray(1,3),["weight"]=5 },
				new JsonObject { ["ink"]="sand", ["range"]=new JsonArray(5,9),["weight"]=3 }),
					["bounds"] = new JsonObject { ["left"]=4, ["right"]=8,["height"]=7 },
					["hinge"]=new JsonObject { ["side"]="inward", ["offset"]=1 }
				},
			new JsonObject { ["key"]="center",["caption"]="Wide stitch",
				["layers"] = new JsonArray(new JsonObject { ["ink"] = "ochre",["weight"]=4,["range"]= new JsonArray(2,4,8) }),
				["bounds"]=new JsonObject { ["left"]=8,["right"]=width,["height"]=9 },["tags"]=new JsonArray("wide","gridded") },
			new JsonObject { ["key"] = "right-fold",["caption"]="Shallow bend",["layers"]=new JsonArray(new JsonObject
				{ ["ink"]="fern", ["weight"]=3,["range"]=new JsonArray(2,5,8),["texture"]=new JsonObject{["pattern"]="crisscross",["repeat"]=6} }),
				["bounds"]=new JsonObject { ["left"]=width, ["right"]=width+4, ["height"]=7 },
			["hinge"] = new JsonObject { ["side"]="outward",["offset"]=-1 } },
			new JsonObject
				{["key"]="right-guard", ["caption"]="A clipped purple corner", ["layers"]=new JsonArray(
				new JsonObject { ["ink"]="plum",["weight"]=3,["range"]=new JsonArray(0,4) },
					new JsonObject { ["ink"]="chalk", ["weight"]=1,["range"]=new JsonArray(6,7,9) }),
				["bounds"] = new JsonObject { ["left"]=width+4,["right"]=width+7,["height"]=6 } },
				new JsonObject
			{ ["key"]="backing",["caption"]="Plain paper behind the folds",["layers"]=new JsonArray(), ["bounds"]=new JsonObject
				{ ["left"]=0, ["right"]=width+7,["height"]=10 },["tags"]=new JsonArray("back","plain") }
		),
		["markIndex"]=new JsonArray(new[] {(Glyph:"pin",Slot:2),(Glyph:"crease",Slot:9),(Glyph:"edge",Slot:18)}
			.Select(mark => { int leaf=mark.Slot/4; return (JsonNode?)new JsonObject
			{ ["glyph"]=mark.Glyph,["position"]=mark.Slot, ["leaf"]=leaf,["visible"]=leaf<4 }; }).ToArray()),
			["printHints"]=new JsonObject {["preferMatte"]=true,["backing"]="cotton",["order"]=new JsonArray("ink","crease","mount"),
		["limits"]=new JsonObject { ["inkLayers"]=3,["foldDepth"]=2,["margin"]=new JsonObject { ["inside"]=1, ["outside"]=3 } }} };
	}
}
