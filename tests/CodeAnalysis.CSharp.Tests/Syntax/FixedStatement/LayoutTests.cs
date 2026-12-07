using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FixedStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chopped_bodies_and_separated_parentheses() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed (int* p = a)
                            *p = 0;

                        fixed (int* p = a)
                        { }

                        fixed (int* p = a)
                        {
                            *p = 0;
                        }

                        fixed (int* p = a)
                            ;

                        fixed (
                            int* p = a
                        )
                            *p = 0;

                        fixed (
                            int* p = a,
                                q = b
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
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_fixed_always_chops_embedded_empty_and_braced_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        ↓fixed (int* p = a) *p = 0;↑

                        ↓fixed (int* p = a) ;↑

                        ↓fixed (int* p = a) { }↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (int* p = a)
                            *p = 0;

                        fixed (int* p = a)
                            ;

                        fixed (int* p = a)
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attached_braces_move_below_header_at_fixed_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        ↓fixed (int* p = a) {
                            *p = 0;
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (int* p = a)
                        {
                            *p = 0;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_starts_remove_gaps_and_use_fixed_relative_baselines_around_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        ↓fixed (int* p = a)


                            // Body.

                            {
                            *p = 0;
                        }↑

                        ↓fixed (int* p = a)

                        *p = 0;↑

                        ↓fixed (int* p = a) // Guard.
                                *p = 0;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (int* p = a)
                        // Body.
                        {
                            *p = 0;
                        }

                        fixed (int* p = a)
                            *p = 0;

                        fixed (int* p = a) // Guard.
                            *p = 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(FixedStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_stacked_fixed_bodies_at_outer_baseline_and_other_statements_one_level_in() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed (int* p = a)
                        fixed (int* q = b)
                        {
                            *p = *q;
                        }

                        fixed (int* p = a)
                        fixed (int* q = b)
                        fixed (int* r = a)
                            *p = *q + *r;

                        fixed (int* p = a)
                            lock (b)
                                *p = 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(FixedStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_stacked_fixed_body_starts_at_outer_baseline_without_gaps_after_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        ↓fixed (int* p = a) fixed (int* q = b)
                        {
                            *p = *q;
                        }↑

                        ↓fixed (int* p = a)

                            // Inner.
                            fixed (int* q = b)
                                *p = *q;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed (int* p = a)
                        fixed (int* q = b)
                        {
                            *p = *q;
                        }

                        fixed (int* p = a)
                        // Inner.
                        fixed (int* q = b)
                            *p = *q;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        ↓fixed

                (int* p = a)
                            *p = 0;↑

                        ↓fixed // keep
                        (int* p = a)
                            *p = 0;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (int* p = a)
                            *p = 0;

                        fixed // keep
                            (int* p = a)
                            *p = 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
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
    public Task Fix_guarded_open_paren_with_multiline_declaration_separates_declaration_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        ↓fixed // keep
                            (int* p = a,
                                q = b)
                            *p = *q;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed // keep
                            (
                                int* p = a,
                                    q = b
                            )
                            *p = *q;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_parenthesis_breaks_use_declaration_and_fixed_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        ↓fixed (
                                int* p = a
                                    )
                            *p = 0;↑

                        ↓fixed (int* p = a
                        )
                            *p = 0;↑

                        ↓fixed (
                            int* p = a)
                            *p = 0;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a)
                    {
                        fixed (
                            int* p = a
                        )
                            *p = 0;

                        fixed (
                            int* p = a
                        )
                            *p = 0;

                        fixed (
                            int* p = a
                        )
                            *p = 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_declaration_starts_after_open_paren_and_closes_at_fixed_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        ↓fixed (int* p = a,
                            q = b)
                            *p = *q;↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] a, int[] b)
                    {
                        fixed (
                            int* p = a,
                                q = b
                        )
                            *p = *q;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_header_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] values)
                    {
                        ↓fixed(int* p = values)
                        { }↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] values)
                    {
                        fixed (int* p = values)
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_header_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    unsafe void M(int[] values)
                    {
                        ↓fixed  	 (  int* p = values  )
                        { }↑
                    }
                }
                """,
                """
                class C
                {
                    unsafe void M(int[] values)
                    {
                        fixed (int* p = values)
                        { }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiple_declarators_take_continuation_baseline_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                unsafe void M(int[] a)
                {
                    ↓fixed (int* r = a, s = a) { }↑
                }
            }
            """,
            """
            class C
            {
                unsafe void M(int[] a)
                {
                    fixed (
                        int* r = a,
                            s = a
                    )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(FixedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_declaration_break_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            unsafe class C
            {
                int[] a = [1];

                void M()
                {
                    fixed (int* p = &↓a
                        [0]↑)
                    { }
                }
            }
            """,
            """
            unsafe class C
            {
                int[] a = [1];

                void M()
                {
                    fixed (int* p = &a[0])
                    { }
                }
            }
            """
        );
}
