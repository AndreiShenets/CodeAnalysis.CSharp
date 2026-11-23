using System.Text.Json.Nodes;

namespace Sample.Project.Layouts;

internal sealed class PaperStripCases
{
	[LayoutCase]
	public async Task Reading_a_deferred_strip_finishes_before_the_next_strip_has_been_filled_001()
	{
		StripFeed feed = new();
		TaskCompletionSource<string> first = new(TaskCreationOptions.RunContinuationsAsynchronously);
		TaskCompletionSource<string> next = new(TaskCreationOptions.RunContinuationsAsynchronously);
		feed.For("loose-001").WithMarks(new Dictionary<string,string> {
			["face"]="left", ["finish"]="rough",
			["step"]="1" }).ReadAs(async () =>
		{ string contents = await first.Task;
			return contents.Trim(); });
		feed.For("following-001").ReadAs(() => next.Task);
		Task<JsonObject> reading = feed.ReadAsync(
			new StripRequest("loose-001", new ReadWindow(["face"], [1, 2], DateTimeOffset.UnixEpoch)),
			CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
		first.SetResult("""{ "caption": "loose edge", "count": 1 }""");
		JsonObject strip = await reading;
		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("loose edge");
		await Check.That(next.Task.IsCompleted).EqualsAsync(false);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_002()
	{
		StripFeed feed = new();
		feed.For("strip-002")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "4",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-002",
				    "ink": "umber",
				    "dots": [2, 4, 5]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-002",
				new ReadWindow(
					["crest", "edge"],
					[2, 4],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-002");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(4);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_003()
	{
		StripFeed feed = new();
		feed.For("blank-003")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "3" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-003", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_004()
	{
		StripFeed feed = new();
		feed.For("bound-004")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-004", new ReadWindow(["margin", "crest"], [4, 9], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_005()
	{
		StripFeed feed = new();
		feed.For("bound-005")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-005", new ReadWindow(["margin", "crest"], [5, 10], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_006()
	{
		StripFeed feed = new();
		feed.For("strip-006")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "8",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-006",
				    "ink": "umber",
				    "dots": [6, 8, 9]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-006",
				new ReadWindow(
					["crest", "edge"],
					[6, 8],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-006");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(8);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_007()
	{
		StripFeed feed = new();
		feed.For("blank-007")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "7" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-007", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_008()
	{
		StripFeed feed = new();
		feed.For("bound-008")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-008", new ReadWindow(["margin", "crest"], [8, 13], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_009()
	{
		StripFeed feed = new();
		feed.For("bound-009")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-009", new ReadWindow(["margin", "crest"], [9, 14], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_010()
	{
		StripFeed feed = new();
		feed.For("strip-010")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "12",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-010",
				    "ink": "umber",
				    "dots": [10, 12, 13]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-010",
				new ReadWindow(
					["crest", "edge"],
					[10, 12],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-010");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(12);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_011()
	{
		StripFeed feed = new();
		feed.For("strip-011")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "13",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-011",
				    "ink": "umber",
				    "dots": [11, 13, 14]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-011",
				new ReadWindow(
					["crest", "edge"],
					[11, 13],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-011");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(13);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_012()
	{
		StripFeed feed = new();
		feed.For("bound-012")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-012", new ReadWindow(["margin", "crest"], [12, 17], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_013()
	{
		StripFeed feed = new();
		feed.For("bound-013")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-013", new ReadWindow(["margin", "crest"], [13, 18], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_014()
	{
		StripFeed feed = new();
		feed.For("bound-014")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-014", new ReadWindow(["margin", "crest"], [14, 19], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_015()
	{
		StripFeed feed = new();
		feed.For("blank-015")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "15" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-015", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_016()
	{
		StripFeed feed = new();
		feed.For("strip-016")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "18",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-016",
				    "ink": "umber",
				    "dots": [16, 18, 19]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-016",
				new ReadWindow(
					["crest", "edge"],
					[16, 18],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-016");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(18);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_017()
	{
		StripFeed feed = new();
		feed.For("blank-017")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "17" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-017", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_018()
	{
		StripFeed feed = new();
		feed.For("bound-018")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-018", new ReadWindow(["margin", "crest"], [18, 23], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_019()
	{
		StripFeed feed = new();
		feed.For("bound-019")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-019", new ReadWindow(["margin", "crest"], [19, 24], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_020()
	{
		StripFeed feed = new();
		feed.For("bound-020")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-020", new ReadWindow(["margin", "crest"], [20, 25], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_021()
	{
		StripFeed feed = new();
		feed.For("bound-021")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-021", new ReadWindow(["margin", "crest"], [21, 26], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_022()
	{
		StripFeed feed = new();
		feed.For("bound-022")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-022", new ReadWindow(["margin", "crest"], [22, 27], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_023()
	{
		StripFeed feed = new();
		feed.For("bound-023")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-023", new ReadWindow(["margin", "crest"], [23, 28], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_024()
	{
		StripFeed feed = new();
		feed.For("bound-024")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-024", new ReadWindow(["margin", "crest"], [24, 29], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_025()
	{
		StripFeed feed = new();
		feed.For("blank-025")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "25" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-025", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_026()
	{
		StripFeed feed = new();
		feed.For("bound-026")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-026", new ReadWindow(["margin", "crest"], [26, 31], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_027()
	{
		StripFeed feed = new();
		feed.For("bound-027")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-027", new ReadWindow(["margin", "crest"], [27, 32], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_028()
	{
		StripFeed feed = new();
		feed.For("bound-028")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-028", new ReadWindow(["margin", "crest"], [28, 33], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_029()
	{
		StripFeed feed = new();
		feed.For("bound-029")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-029", new ReadWindow(["margin", "crest"], [29, 34], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_030()
	{
		StripFeed feed = new();
		feed.For("strip-030")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "32",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-030",
				    "ink": "umber",
				    "dots": [30, 32, 33]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-030",
				new ReadWindow(
					["crest", "edge"],
					[30, 32],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-030");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(32);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_031()
	{
		StripFeed feed = new();
		feed.For("blank-031")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "31" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-031", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_032()
	{
		StripFeed feed = new();
		feed.For("blank-032")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "32" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-032", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_033()
	{
		StripFeed feed = new();
		feed.For("bound-033")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-033", new ReadWindow(["margin", "crest"], [33, 38], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_034()
	{
		StripFeed feed = new();
		feed.For("bound-034")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-034", new ReadWindow(["margin", "crest"], [34, 39], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_035()
	{
		StripFeed feed = new();
		feed.For("bound-035")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-035", new ReadWindow(["margin", "crest"], [35, 40], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_036()
	{
		StripFeed feed = new();
		feed.For("bound-036")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-036", new ReadWindow(["margin", "crest"], [36, 41], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_037()
	{
		StripFeed feed = new();
		feed.For("blank-037")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "37" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-037", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_038()
	{
		StripFeed feed = new();
		feed.For("blank-038")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "38" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-038", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_039()
	{
		StripFeed feed = new();
		feed.For("strip-039")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "41",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-039",
				    "ink": "umber",
				    "dots": [39, 41, 42]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-039",
				new ReadWindow(
					["crest", "edge"],
					[39, 41],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-039");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(41);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_040()
	{
		StripFeed feed = new();
		feed.For("bound-040")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-040", new ReadWindow(["margin", "crest"], [40, 45], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_041()
	{
		StripFeed feed = new();
		feed.For("strip-041")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "43",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-041",
				    "ink": "umber",
				    "dots": [41, 43, 44]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-041",
				new ReadWindow(
					["crest", "edge"],
					[41, 43],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-041");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(43);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_042()
	{
		StripFeed feed = new();
		feed.For("bound-042")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-042", new ReadWindow(["margin", "crest"], [42, 47], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_043()
	{
		StripFeed feed = new();
		feed.For("bound-043")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-043", new ReadWindow(["margin", "crest"], [43, 48], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_044()
	{
		StripFeed feed = new();
		feed.For("strip-044")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "46",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-044",
				    "ink": "umber",
				    "dots": [44, 46, 47]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-044",
				new ReadWindow(
					["crest", "edge"],
					[44, 46],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-044");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(46);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_045()
	{
		StripFeed feed = new();
		feed.For("bound-045")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-045", new ReadWindow(["margin", "crest"], [45, 50], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task A_bound_reader_uses_the_selected_foil_and_keeps_the_caption_when_a_mark_is_absent_046()
	{
		StripFeed feed = new();
		feed.For("bound-046")
			.ReadAs("paper strip", """{ "caption": "Satin edge", "marks": [] }""");

		JsonObject strip = await feed
			.ReadAsync(new StripRequest("bound-046", new ReadWindow(["margin", "crest"], [46, 51], DateTimeOffset.UnixEpoch)), CancellationToken.None);

		await Check.That(strip["caption"]?.GetValue<string>()).EqualsAsync("Satin edge");
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_047()
	{
		StripFeed feed = new();
		feed.For("blank-047")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "47" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-047", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_the_first_blank_strip_keeps_empty_marks_048()
	{
		StripFeed feed = new();
		feed.For("blank-048")
			.WithMarks(new Dictionary<string, string> { ["ink"] = "none", ["size"] = "48" })
			.ReadAs("paper strip", """{ "marks": [], "count": 0, "caption": null }""");

		JsonObject strip = await feed.ReadAsync(
			new StripRequest("blank-048", new ReadWindow([], [], DateTimeOffset.UnixEpoch)),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(0);
		await Check.That(strip["marks"]?.AsArray().Count).EqualsAsync(0);
	}

	[LayoutCase]
	public async Task Reading_a_strip_uses_the_supplied_coordinates_and_keeps_the_original_order_049()
	{
		StripFeed feed = new();
		feed.For("strip-049")
			.WithMarks(
				new Dictionary<string, string>
				{
					["crest"] = "linen",
					["edge"] = "umber",
					["size"] = "51",
					["fold"] = "flat",
					["reverse"] = "dry"
				}
			)
			.ReadAs(
				"paper strip",
				"""
				{
				  "marks": [{
				    "glyph": "slant-049",
				    "ink": "umber",
				    "dots": [49, 51, 52]
				  }],
				  "count": 1,
				  "caption": "Folded slip"
				}
				"""
			);

		JsonObject strip = await feed.ReadAsync(
			new StripRequest(
				"strip-049",
				new ReadWindow(
					["crest", "edge"],
					[49, 51],
					new DateTimeOffset(2044, 5, 6, 11, 0, 0, TimeSpan.Zero)
				)
			),
			CancellationToken.None
		);

		await Check.That(strip["count"]?.GetValue<int>()).EqualsAsync(1);
		await Check.That(strip["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("slant-049");
		await Check.That(strip["marks"]?[0]?["dots"]?[1]?.GetValue<int>()).EqualsAsync(51);
	}
}
