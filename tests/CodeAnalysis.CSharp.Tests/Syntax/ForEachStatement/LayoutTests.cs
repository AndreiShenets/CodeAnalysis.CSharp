using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_type_forms_chopped_bodies_and_expanded_headers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(
                    int[] values,
                    (int, string)[] pairs,
                    System.Collections.Generic.IAsyncEnumerable<int> rows
                )
                {
                    foreach (var item in values)
                        continue;

                    foreach (int item in values)
                    { }

                    foreach ((int, string) pair in pairs)
                    {
                        continue;
                    }

                    foreach (ref readonly int item in new System.ReadOnlySpan<int>(values))
                        ;

                    await foreach (var row in rows)
                        continue;

                    foreach (
                        int item
                        in values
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
            typeof(ForEachStatementSyntax),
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
                    int[] values,
                    System.Collections.Generic.IAsyncEnumerable<int> rows
                )
                {
                    ↓foreach (var item in values) continue;↑

                    ↓foreach (int item in values) ;↑

                    ↓await foreach (var row in rows) { }↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(
                    int[] values,
                    System.Collections.Generic.IAsyncEnumerable<int> rows
                )
                {
                    foreach (var item in values)
                        continue;

                    foreach (int item in values)
                        ;

                    await foreach (var row in rows)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                void M(int[] values)
                {
                    ↓foreach (var item in values) // each


                continue;↑

                    ↓foreach (int item in values)

                            {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    foreach (var item in values) // each
                        continue;

                    foreach (int item in values)
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                void M(int[] values)
                {
                    ↓foreach

            (var item in values)
                        continue;↑

                    ↓foreach // keep
                    (var item in values)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    foreach (var item in values)
                        continue;

                    foreach // keep
                        (var item in values)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<int> rows)
                {
                    ↓await
                        foreach (var row in rows)
                        continue;↑

                    ↓await // keep
                    foreach (var row in rows
                        ) continue;↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.Collections.Generic.IAsyncEnumerable<int> rows)
                {
                    await foreach (var row in rows)
                        continue;

                    await // keep
                        foreach (
                            var row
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
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_header_part_breaks_expand_header_join_within_parts_and_continue_guarded_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] values)
                {
                    ↓foreach (var item

                        in values) continue;↑

                    ↓foreach (int item in
                            values)
                        continue;↑

                    ↓foreach (int
                        item in values)
                        continue;↑

                    ↓foreach (int // keep
                            item in values)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    foreach (
                        var item
                        in values
                    )
                        continue;

                    foreach (int item in values)
                        continue;

                    foreach (int item in values)
                        continue;

                    foreach (
                        int // keep
                            item
                        in values
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_type_source_or_open_paren_break_expands_header_without_changing_part_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M((int, string)[] pairs, int[] values)
                {
                    ↓foreach ((
                            int,
                            string
                        ) pair in pairs)
                        continue;↑

                    ↓foreach (var item in values
                            .Skip(1))
                        continue;↑

                    ↓foreach (
                            var item in values)
                    {
                    }↑
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M((int, string)[] pairs, int[] values)
                {
                    foreach (
                        (
                            int,
                            string
                        ) pair
                        in pairs
                    )
                        continue;

                    foreach (
                        var item
                        in values
                            .Skip(1)
                    )
                        continue;

                    foreach (
                        var item
                        in values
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
            typeof(ForEachStatementSyntax),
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
                void M(int[] values)
                {
                    ↓foreach (var item in values
                    )
                        continue;↑

                    ↓foreach (var item in values // keep
                    )
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    foreach (
                        var item
                        in values
                    )
                        continue;

                    foreach (
                        var item
                        in values // keep
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                void M(int[] values)
                {
                    ↓foreach // keep
                    (var item
                        in values) continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int[] values)
                {
                    foreach // keep
                        (
                            var item
                            in values
                        )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                async Task M((int, int)[] values, IAsyncEnumerable<int> rows)
                {
                    ↓foreach((int, int)value in(values))
                    { }↑
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<int> rows)
                {
                    foreach ((int, int) value in (values))
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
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
                async Task M((int, int)[] values, IAsyncEnumerable<int> rows)
                {
                    ↓foreach  	 (  (int, int)  value  in  (values)  )
                    { }↑

                    ↓await  foreach (int  value  in rows)
                    { }↑
                }
            }
            """,
            """
            using System.Collections.Generic;
            using System.Threading.Tasks;

            class C
            {
                async Task M((int, int)[] values, IAsyncEnumerable<int> rows)
                {
                    foreach ((int, int) value in (values))
                    { }

                    await foreach (int value in rows)
                    { }
                }
            }
            """
        );
}
