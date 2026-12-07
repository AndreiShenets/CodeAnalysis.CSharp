using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_headers_omitted_sections_chopped_bodies_and_expanded_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    for (int k = 0; k < n; k++)
                        continue;

                    for (; ; )
                    { }

                    for (; i < n;)
                    {
                        i++;
                    }

                    for (i = 0, j = n; i < j; i++, j--)
                        continue;

                    for (
                        i = 0,
                            j = n;
                        i < j;
                        i++,
                            j--
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_line_for_always_chops_embedded_statement_and_braced_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    ↓for (int i = 0; i < n; i++) continue;↑

                    ↓for (; ; ) { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    for (int i = 0; i < n; i++)
                        continue;

                    for (; ; )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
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
    public Task Fix_body_starts_remove_gaps_and_use_for_relative_baselines_after_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    ↓for (int i = 0; i < n; i++) // each


                continue;↑

                    ↓for (; ; )

                            {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    for (int i = 0; i < n; i++) // each
                        continue;

                    for (; ; )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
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
                void M(int n)
                {
                    ↓for

            (int i = 0; i < n; i++)
                        continue;↑

                    ↓for // keep
                    (int i = 0; i < n; i++)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    for (int i = 0; i < n; i++)
                        continue;

                    for // keep
                        (int i = 0; i < n; i++)
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_header_starts_after_open_paren_chops_sections_and_lists_and_closes_at_for_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    ↓for (i = 0, j = n; i < j;
                        i++, j--)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    for (
                        i = 0,
                            j = n;
                        i < j;
                        i++,
                            j--
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_break_after_open_paren_expands_single_line_declaration_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    ↓for (
                            int i = 0; i < n; i++)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    for (
                        int i = 0;
                        i < n;
                        i++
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
            typeof(ForStatementSyntax),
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
                void M(int i, int j, int n)
                {
                    ↓for (i = 0, j = n; i < j; i++
                    )
                        continue;↑

                    ↓for (i = 0; i < n; i++ // keep
                    )
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    for (
                        i = 0,
                            j = n;
                        i < j;
                        i++
                    )
                        continue;

                    for (
                        i = 0;
                        i < n;
                        i++ // keep
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_separators_join_preceding_parts_and_owned_header_gaps_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    ↓for (i = 0
                        , j = n


                        ; i < j
                        ;

                        i++
                    )
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int j, int n)
                {
                    for (
                        i = 0,
                            j = n;
                        i < j;
                        i++
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_expanded_header_keeps_omitted_section_semicolon_on_its_own_section_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int i, int n)
                {
                    ↓for (
                        ; i < n;)
                        i++;↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int n)
                {
                    for (
                        ;
                        i < n;
                    )
                        i++;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_header_delimiters_and_separators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int i, int j)
                {
                    ↓for(i = 0,j = 1;i < j;i++,j--)
                    { }↑

                    ↓for(;;)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int j)
                {
                    for (i = 0, j = 1; i < j; i++, j--)
                    { }

                    for (; ; )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_delimiters_and_separators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int i, int j)
                {
                    ↓for  	 (  i = 0  ,  j = 1  ;  i < j  ;  i++  ,  j--  )
                    { }↑

                    ↓for  (  ;  ;  )
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int i, int j)
                {
                    for (i = 0, j = 1; i < j; i++, j--)
                    { }

                    for (; ; )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_conditional_incrementor_uses_incrementor_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n, bool a, bool b)
                {
                    ↓for (int i = 0; i < n; i += a ? 1 : b ? 2 : 0) return;↑
                }
            }
            """,
            """
            class C
            {
                void M(int n, bool a, bool b)
                {
                    for (
                        int i = 0;
                        i < n;
                        i +=
                            a
                                ? 1
                                : b
                                    ? 2
                                    : 0
                    )
                        return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute = "Single declarator initializer"
        )
    ]
    public Task Fix_nested_conditional_declaration_initializer_uses_declaration_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, int n)
                {
                    ↓for (int i = isA ? 1 : isB ? 2 : 0; i < n; i++)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, int n)
                {
                    for (
                        int i =
                            isA
                                ? 1
                                : isB
                                    ? 2
                                    : 0;
                        i < n;
                        i++
                    )
                        continue;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ForStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_condition_break_keeps_header_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(bool done)
                    {
                        for (int i = 0; ↓!
                            done↑; i++)
                        { }
                    }
                }
                """,
                """
                class C
                {
                    void M(bool done)
                    {
                        for (int i = 0; !done; i++)
                        { }
                    }
                }
                """
            );
}
