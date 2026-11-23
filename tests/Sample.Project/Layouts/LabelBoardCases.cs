using System.Text.Json.Nodes;

namespace Sample.Project.Layouts;

internal sealed class LabelBoardCases
{
	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_001()
	{ LabelBoard board = new(); await board.PlaceAsync("sample-001",LabelJson.Make("sample-001","Spare",0));
		BoardReply response=await board.PlaceAsync("paper-001",new JsonObject { ["key"]="paper-001",["caption"]="Faint arc 1",["shade"]=1,
			["printing"]=new JsonObject { ["stock"]="reed", ["matte"]=true,
			["faces"]=new JsonArray(new JsonObject{["side"]="front", ["inks"]=new JsonArray("sand","linen"),
				["marks"]=new JsonArray(4,8,12),["pressure"]=3 },
				new JsonObject { ["side"]="reverse",
				["inks"]=new JsonArray("slate"), ["marks"]=new JsonArray(3,5,7),["pressure"]=1 }),
				["trim"]=new JsonObject { ["left"]=2,["right"]=4,["guides"]=new JsonArray(
			new JsonObject { ["edge"]="spine",["position"]=2 },new JsonObject{["edge"]="rim",["position"]=11}) } },
			["creases"]= new JsonArray(new JsonObject { ["name"]="shallow",["position"]=5,
				["samples"]=new JsonArray(new JsonObject { ["angle"]=30,["passed"]=true },
				new JsonObject { ["angle"]=45,["passed"]=true }) }, new JsonObject
			{ ["name"]="deep",["position"]=9,["samples"]=new JsonArray(new JsonObject{["angle"]=60, ["passed"]=false }) }),
		["display"]=new JsonObject { ["frame"]="plain",["labels"]=new JsonArray("front","small"),
			["bounds"]= new JsonObject { ["width"]=14,["height"]=8,["rotation"]=0 } } });
		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync(); await Check.That(contents).ContainsAsync("Faint arc 1"); }

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_002()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-002", LabelJson.Make("sample-002", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-002", LabelJson.Make("paper-002", "Faint arc 2", 2));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 2");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_003()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-003", LabelJson.Make("sample-003", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-003",
				LabelJson.Make("paper-003", "Faint arc 3", 3)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 3");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_004()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-004", "Draft 4", 4);
		payload.Remove("shade");

		BoardReply response = await board.PlaceAsync("trial-004", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("shade");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_005()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-005", "Draft 5", 5);
		payload.Remove("key");

		BoardReply response = await board.PlaceAsync("trial-005", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_006()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-006", "Draft 6", 6);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-006", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_007()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-007", LabelJson.Make("sample-007", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-007",
				LabelJson.Make("paper-007", "Faint arc 7", 7)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 7");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_008()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-008", "Draft 8", 8);
		payload.Remove("key");

		BoardReply response = await board.PlaceAsync("trial-008", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_009()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-009", "Draft 9", 9);
		payload.Remove("caption");

		BoardReply response =
			await board.PlaceAsync(
				"trial-009",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_010()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-010", LabelJson.Make("sample-010", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-010",
				LabelJson.Make("paper-010", "Faint arc 10", 10)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 10");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_011()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-011", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-011",
				Caption = "Angular guide 11",
				Shade = 11,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 11
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 11,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-011");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_012()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-012", LabelJson.Make("sample-012", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-012",
				LabelJson.Make("paper-012", "Faint arc 12", 12)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 12");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_013()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-013", "Draft 13", 13);
		payload.Remove("shade");

		BoardReply response =
			await board.PlaceAsync(
				"trial-013",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("shade");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_014()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-014", "Draft 14", 14);
		payload.Remove("key");

		BoardReply response =
			await board.PlaceAsync(
				"trial-014",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_015()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-015", LabelJson.Make("sample-015", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-015",
				LabelJson.Make("paper-015", "Faint arc 15", 15)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 15");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_016()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-016", "Draft 16", 16);
		payload.Remove("shade");

		BoardReply response =
			await board.PlaceAsync(
				"trial-016",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("shade");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_017()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-017", "Draft 17", 17);
		payload.Remove("key");

		BoardReply response =
			await board.PlaceAsync(
				"trial-017",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_018()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-018", "Draft 18", 18);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-018", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_019()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-019", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-019",
				Caption = "Angular guide 19",
				Shade = 19,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 19
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 19,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-019");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_020()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-020", LabelJson.Make("sample-020", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-020", LabelJson.Make("paper-020", "Faint arc 20", 20));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 20");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_021()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-021", LabelJson.Make("sample-021", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-021",
				LabelJson.Make("paper-021", "Faint arc 21", 21)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 21");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_022()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-022", LabelJson.Make("sample-022", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-022", LabelJson.Make("paper-022", "Faint arc 22", 22));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 22");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_023()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-023", LabelJson.Make("sample-023", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-023",
				LabelJson.Make("paper-023", "Faint arc 23", 23)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 23");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_024()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-024", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-024",
				Caption = "Angular guide 24",
				Shade = 24,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 24
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 24,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-024");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_025()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-025", Caption = "Broad shadow 25", Shade = 25 });

		BoardReply response = await board.ReadAsync("INK-025");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 25");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_026()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-026", LabelJson.Make("sample-026", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-026",
				LabelJson.Make("paper-026", "Faint arc 26", 26)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 26");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_027()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-027", Caption = "Broad shadow 27", Shade = 27 });

		BoardReply response = await board.ReadAsync("INK-027");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 27");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_028()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-028", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-028",
				Caption = "Angular guide 28",
				Shade = 28,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 28
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 28,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-028");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_029()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-029", Caption = "Broad shadow 29", Shade = 29 });

		BoardReply response = await board.ReadAsync("INK-029");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 29");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_030()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-030", Caption = "Broad shadow 30", Shade = 30 });

		BoardReply response = await board.ReadAsync("INK-030");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 30");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_031()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-031", Caption = "Broad shadow 31", Shade = 31 });

		BoardReply response = await board.ReadAsync("INK-031");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 31");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_032()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-032", Caption = "Broad shadow 32", Shade = 32 });

		BoardReply response = await board.ReadAsync("INK-032");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 32");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_033()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-033", Caption = "Broad shadow 33", Shade = 33 });

		BoardReply response = await board.ReadAsync("INK-033");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 33");
	}

	[LayoutCase]
	public async Task Listing_labels_applies_the_requested_order_before_choosing_the_first_labels_034()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "quill-034", Caption = "Quill", Shade = 38 });
		await board.PlaceAsync(new() { Key = "brush-034", Caption = "Brush", Shade = 35 });
		await board.PlaceAsync(
			new()
			{
				Key = "guide-034",
				Caption = "Guide",
				Shade = 36
			}
		);

		BoardReply response = await board.ListAsync(new(predicate: label => label.Shade > 34, sort: label => label.Caption, take: 2));
		JsonObject json = await response.ReadObjectAsync();
		JsonArray? rows = json["labels"] as JsonArray;
		string[] keys =
			(rows ?? new JsonArray())
				.Select(row => (row as JsonObject)?["key"]?.GetValue<string>() ?? string.Empty)
				.ToArray();

		await Check.That(keys.Length).EqualsAsync(2);
		await Check.That(keys[0]).EqualsAsync("brush-034");
		await Check.That(keys[1]).EqualsAsync("guide-034");
	}

	[LayoutCase]
	public async Task Listing_labels_applies_the_requested_order_before_choosing_the_first_labels_035()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "quill-035", Caption = "Quill", Shade = 39 });
		await board.PlaceAsync(new() { Key = "brush-035", Caption = "Brush", Shade = 36 });
		await board.PlaceAsync(
			new()
			{
				Key = "guide-035",
				Caption = "Guide",
				Shade = 37
			}
		);

		BoardReply response = await board.ListAsync(new(predicate: label => label.Shade > 35, sort: label => label.Caption, take: 2));
		JsonObject json = await response.ReadObjectAsync();
		JsonArray? rows = json["labels"] as JsonArray;
		string[] keys =
			(rows ?? new JsonArray())
				.Select(row => (row as JsonObject)?["key"]?.GetValue<string>() ?? string.Empty)
				.ToArray();

		await Check.That(keys.Length).EqualsAsync(2);
		await Check.That(keys[0]).EqualsAsync("brush-035");
		await Check.That(keys[1]).EqualsAsync("guide-035");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_036()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-036", "Draft 36", 36);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-036", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_037()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-037", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-037",
				Caption = "Angular guide 37",
				Shade = 37,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 37
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 37,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-037");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_038()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-038", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-038",
				Caption = "Angular guide 38",
				Shade = 38,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 38
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 38,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-038");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_039()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-039", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-039",
				Caption = "Angular guide 39",
				Shade = 39,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 39
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 39,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-039");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_040()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-040", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-040",
				Caption = "Angular guide 40",
				Shade = 40,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 40
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 40,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-040");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_041()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-041", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-041",
				Caption = "Angular guide 41",
				Shade = 41,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 41
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 41,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-041");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_042()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-042", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-042",
				Caption = "Angular guide 42",
				Shade = 42,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 42
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 42,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-042");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_043()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-043", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-043",
				Caption = "Angular guide 43",
				Shade = 43,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 43
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 43,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-043");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_044()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-044", LabelJson.Make("sample-044", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-044",
				LabelJson.Make("paper-044", "Faint arc 44", 44)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 44");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_045()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-045", LabelJson.Make("sample-045", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-045",
				LabelJson.Make("paper-045", "Faint arc 45", 45)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 45");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_046()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-046", LabelJson.Make("sample-046", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-046",
				LabelJson.Make("paper-046", "Faint arc 46", 46)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 46");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_047()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-047", "Draft 47", 47);
		payload.Remove("key");

		BoardReply response =
			await board.PlaceAsync(
				"trial-047",
				payload
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_048()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-048", "Draft 48", 48);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-048", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_049()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-049", "Draft 49", 49);
		payload.Remove("shade");

		BoardReply response = await board.PlaceAsync("trial-049", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("shade");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_050()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-050", LabelJson.Make("sample-050", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-050", LabelJson.Make("paper-050", "Faint arc 50", 50));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 50");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_051()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-051", Caption = "Broad shadow 51", Shade = 51 });

		BoardReply response = await board.ReadAsync("INK-051");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 51");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_052()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-052", Caption = "Broad shadow 52", Shade = 52 });

		BoardReply response = await board.ReadAsync("INK-052");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 52");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_053()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-053", Caption = "Broad shadow 53", Shade = 53 });

		BoardReply response = await board.ReadAsync("INK-053");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 53");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_054()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-054", Caption = "Broad shadow 54", Shade = 54 });

		BoardReply response = await board.ReadAsync("INK-054");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 54");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_055()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-055", Caption = "Broad shadow 55", Shade = 55 });

		BoardReply response = await board.ReadAsync("INK-055");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 55");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_056()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-056", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-056",
				Caption = "Angular guide 56",
				Shade = 56,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 56
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 56,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-056");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_057()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-057", Caption = "Broad shadow 57", Shade = 57 });

		BoardReply response = await board.ReadAsync("INK-057");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 57");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_058()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-058", Caption = "Broad shadow 58", Shade = 58 });

		BoardReply response = await board.ReadAsync("INK-058");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 58");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_059()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-059", Caption = "Broad shadow 59", Shade = 59 });

		BoardReply response = await board.ReadAsync("INK-059");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 59");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_060()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-060", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-060",
				Caption = "Angular guide 60",
				Shade = 60,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 60
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 60,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-060");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_061()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-061", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-061",
				Caption = "Angular guide 61",
				Shade = 61,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 61
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 61,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-061");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_062()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-062", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-062",
				Caption = "Angular guide 62",
				Shade = 62,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 62
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 62,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-062");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_063()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-063", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-063",
				Caption = "Angular guide 63",
				Shade = 63,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 63
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 63,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-063");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_064()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-064", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-064",
				Caption = "Angular guide 64",
				Shade = 64,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 64
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 64,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-064");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_065()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-065", LabelJson.Make("sample-065", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-065",
				LabelJson.Make("paper-065", "Faint arc 65", 65)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 65");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_066()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-066", LabelJson.Make("sample-066", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-066",
				LabelJson.Make("paper-066", "Faint arc 66", 66)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 66");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_067()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-067", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-067",
				Caption = "Angular guide 67",
				Shade = 67,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 67
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 67,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-067");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_068()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-068", LabelJson.Make("sample-068", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-068",
				LabelJson.Make("paper-068", "Faint arc 68", 68)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 68");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_069()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-069", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-069",
				Caption = "Angular guide 69",
				Shade = 69,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 69
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 69,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-069");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_070()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-070", LabelJson.Make("sample-070", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-070",
				LabelJson.Make("paper-070", "Faint arc 70", 70)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 70");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_071()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-071", "Draft 71", 71);
		payload.Remove("key");

		BoardReply response = await board.PlaceAsync("trial-071", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("key");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_072()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-072", "Draft 72", 72);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-072", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_073()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-073", "Draft 73", 73);
		payload.Remove("shade");

		BoardReply response = await board.PlaceAsync("trial-073", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("shade");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_074()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-074", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-074",
				Caption = "Angular guide 74",
				Shade = 74,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 74
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 74,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-074");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_label_needs_a_complete_set_of_fields_075()
	{
		LabelBoard board = new();
		JsonObject payload = LabelJson.Make("trial-075", "Draft 75", 75);
		payload.Remove("caption");

		BoardReply response = await board.PlaceAsync("trial-075", payload);

		await Check.That(response.State).EqualsAsync(ReplyState.Incomplete);
		await Check.That(await response.ReadTextAsync()).ContainsAsync("caption");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_076()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-076", LabelJson.Make("sample-076", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-076", LabelJson.Make("paper-076", "Faint arc 76", 76));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 76");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_077()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-077", LabelJson.Make("sample-077", "Spare", 0));

		BoardReply response =
			await board.PlaceAsync(
				"paper-077",
				LabelJson.Make("paper-077", "Faint arc 77", 77)
			);

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 77");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_078()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-078", LabelJson.Make("sample-078", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-078", LabelJson.Make("paper-078", "Faint arc 78", 78));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 78");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_079()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-079", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-079",
				Caption = "Angular guide 79",
				Shade = 79,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 79
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 79,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-079");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_080()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-080", LabelJson.Make("sample-080", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-080", LabelJson.Make("paper-080", "Faint arc 80", 80));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 80");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_081()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-081", LabelJson.Make("sample-081", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-081", LabelJson.Make("paper-081", "Faint arc 81", 81));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 81");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_082()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-082", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-082",
				Caption = "Angular guide 82",
				Shade = 82,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 82
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 82,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-082");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_083()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-083", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-083",
				Caption = "Angular guide 83",
				Shade = 83,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 83
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 83,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-083");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Placing_a_fresh_label_produces_a_readable_copy_of_the_caption_and_shade_084()
	{
		LabelBoard board = new();
		await board.PlaceAsync("sample-084", LabelJson.Make("sample-084", "Spare", 0));

		BoardReply response = await board.PlaceAsync("paper-084", LabelJson.Make("paper-084", "Faint arc 84", 84));

		await Check.That(response.State).EqualsAsync(ReplyState.Placed);
		string contents = await response.ReadTextAsync();
		await Check.That(contents).ContainsAsync("Faint arc 84");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_085()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-085", Caption = "Broad shadow 85", Shade = 85 });

		BoardReply response = await board.ReadAsync("INK-085");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 85");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_086()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-086", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-086",
				Caption = "Angular guide 86",
				Shade = 86,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 86
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 86,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-086");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_087()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-087", Caption = "Broad shadow 87", Shade = 87 });

		BoardReply response = await board.ReadAsync("INK-087");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 87");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_088()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-088", Caption = "Broad shadow 88", Shade = 88 });

		BoardReply response = await board.ReadAsync("INK-088");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 88");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_089()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-089", Caption = "Broad shadow 89", Shade = 89 });

		BoardReply response = await board.ReadAsync("INK-089");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 89");
	}

	[LayoutCase]
	public async Task Finding_a_label_uses_the_canonical_spelling_without_changing_its_display_text_090()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "ink-090", Caption = "Broad shadow 90", Shade = 90 });

		BoardReply response = await board.ReadAsync("INK-090");

		await Check.That(response.State).EqualsAsync(ReplyState.Found);
		JsonObject contents = await response.ReadObjectAsync();
		await Check.That(contents["caption"]?.GetValue<string>()).EqualsAsync("Broad shadow 90");
	}

	[LayoutCase]
	public async Task Listing_paper_labels_keeps_their_nested_ink_values_and_reports_the_size_of_the_result_091()
	{
		LabelBoard board = new();
		await board.PlaceAsync(new() { Key = "offcut-091", Caption = "Offcut", Shade = -1 });
		await board.PlaceAsync(
			new()
			{
				Key = "main-091",
				Caption = "Angular guide 91",
				Shade = 91,
				Marks =
					[
						new()
						{
							Glyph = "tick",
							Position = 91
						}
					]
			}
		);

		BoardReply response = await board.ListAsync(
			new(
				predicate: row => row.Shade >= 91,
				sort: row => row.Caption,
				take: 1
			)
		);

		JsonObject json = await response.ReadObjectAsync();
		JsonArray labels = json["labels"] as JsonArray ?? throw new InvalidOperationException("No paper labels were written.");
		JsonObject label = labels[0] as JsonObject ?? throw new InvalidOperationException("Expected a paper label.");

		await Check.That(labels.Count).EqualsAsync(1);
		await Check.That(label["key"]?.GetValue<string>()).EqualsAsync("main-091");
		await Check.That(label["marks"]?[0]?["glyph"]?.GetValue<string>()).EqualsAsync("tick");
	}
}
