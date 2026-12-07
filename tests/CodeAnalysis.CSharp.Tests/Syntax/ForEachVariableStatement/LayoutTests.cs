using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachVariableStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_variable_forms_chopped_bodies_and_expanded_headers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(
                    (int, string)[] pairs,
                    System.Collections.Generic.IAsyncEnumerable<(int, string)> rows
                )
                {
                    foreach (var (k, v) in pairs)
                        continue;

                    foreach ((int id, var name) in pairs)
                    { }

                    foreach (var ((id, name), _) in new[] { ((0, "a"), 1) })
                    {
                        continue;
                    }

                    foreach ((var id, _) in pairs)
                        ;

                    await foreach (var (k, v) in rows)
                        continue;

                    foreach (
                        var (k, v)
                        in pairs
                    )
                        continue;

                    foreach (
                        (
                            var id,
                            var name
                        )
                        in pairs
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_foreach_always_chops_embedded_empty_and_braced_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(
                    (int, string)[] pairs,
                    System.Collections.Generic.IAsyncEnumerable<(int, string)> rows
                )
                {
                    ↓foreach (var (key, value) in pairs) continue;↑

                    ↓foreach ((var id, _) in pairs) ;↑

                    ↓await foreach ((var id, var name) in rows) { }↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(
                    (int, string)[] pairs,
                    System.Collections.Generic.IAsyncEnumerable<(int, string)> rows
                )
                {
                    foreach (var (key, value) in pairs)
                        continue;

                    foreach ((var id, _) in pairs)
                        ;

                    await foreach ((var id, var name) in rows)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_starts_remove_gaps_and_use_foreach_relative_baselines_after_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach (var (key, value) in pairs) // each


                continue;↑

                    ↓foreach ((var id, _) in pairs)

                            {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (var (key, value) in pairs) // each
                        continue;

                    foreach ((var id, _) in pairs)
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach

            (var (key, value) in pairs)
                        continue;↑

                    ↓foreach // keep
                    (var (key, value) in pairs)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (var (key, value) in pairs)
                        continue;

                    foreach // keep
                        (var (key, value) in pairs)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_await_foreach_break_joins_but_comment_indents_guarded_foreach_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<(int, string)> rows)
                {
                    ↓await
                        foreach ((var id, _) in rows)
                        continue;↑

                    ↓await // keep
                    foreach ((var id, _) in rows
                        ) continue;↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<(int, string)> rows)
                {
                    await foreach ((var id, _) in rows)
                        continue;

                    await // keep
                        foreach (
                            (var id, _)
                            in rows
                        )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_breaks_around_in_expand_header_join_in_with_source_and_remove_owned_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach (var (key, value)

                        in pairs) continue;↑

                    ↓foreach ((var id, _) in
                            pairs)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (
                        var (key, value)
                        in pairs
                    )
                        continue;

                    foreach ((var id, _) in pairs)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_variable_source_or_open_paren_break_expands_header_without_changing_part_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach ((
                            var key,
                            var value
                        ) in pairs)
                        continue;↑

                    ↓foreach (var (key, value) in pairs
                            .Skip(1))
                        continue;↑

                    ↓foreach (
                            var (key, value) in pairs)
                    {
                    }↑
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (
                        (
                            var key,
                            var value
                        )
                        in pairs
                    )
                        continue;

                    foreach (
                        var (key, value)
                        in pairs
                            .Skip(1)
                    )
                        continue;

                    foreach (
                        var (key, value)
                        in pairs
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_or_comment_guarded_close_paren_break_expands_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach (var (key, value) in pairs
                    )
                        continue;↑

                    ↓foreach (var (key, value) in pairs // keep
                    )
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach (
                        var (key, value)
                        in pairs
                    )
                        continue;

                    foreach (
                        var (key, value)
                        in pairs // keep
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_multiline_header_uses_foreach_baseline_plus_one_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    ↓foreach // keep
                    (var (key, value)
                        in pairs) continue;↑
                }
            }
            """,
            """
            class C
            {
                void M((int, string)[] pairs)
                {
                    foreach // keep
                        (
                            var (key, value)
                            in pairs
                        )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_header_delimiters_and_in_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<(int, int)> rows)
                {
                    ↓foreach(var (x, y) in(values))
                    { }↑
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<(int, int)> rows)
                {
                    foreach (var (x, y) in (values))
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_header_delimiters_and_in_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<(int, int)> rows)
                {
                    ↓foreach  	 (  var (x, y)  in  (values)  )
                    { }↑

                    ↓await  foreach (var (x, y)  in rows)
                    { }↑
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<(int, int)> rows)
                {
                    foreach (var (x, y) in (values))
                    { }

                    await foreach (var (x, y) in rows)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_header_expansion_places_deconstruction_entries_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    (string, string, string)[] items = [];

                    ↓foreach ((string alphaName, string betaName, string gammaName) in items)
                    {
                        System.Console.WriteLine(alphaName);
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    (string, string, string)[] items = [];

                    foreach (
                        (
                            string alphaName,
                            string betaName,
                            string gammaName
                        )
                        in items
                    )
                    {
                        System.Console.WriteLine(alphaName);
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_designation_break_keeps_header_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M((int, int)[] pairs)
                    {
                        foreach (↓var
                            (key, _)↑ in pairs)
                        {
                        }
                    }
                }
                """,
                """
                class C
                {
                    void M((int, int)[] pairs)
                    {
                        foreach (var (key, _) in pairs)
                        {
                        }
                    }
                }
                """
            );
}
