using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IfStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_chopped_bodies_and_separated_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;

                    if (a)
                    { }
                    else
                    {
                        M(a, b);
                    }

                    if (
                        a && b
                    )
                        return;

                    if (a
                        && b
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_single_line_if_always_chops_embedded_statement_braced_body_and_else() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a) return;↑

                    ↓if (a) { }↑

                    ↓if (a) { } else { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;

                    if (a)
                    { }

                    if (a)
                    { }
                    else
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_attached_braces_move_below_header_and_else_starts_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a) {
                        M(a, b);
                    } else {
                        return;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                    {
                        M(a, b);
                    }
                    else
                    {
                        return;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_body_and_else_starts_remove_gaps_and_use_if_baseline_with_leading_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a)


                    {
                        M(a, b);
                    }

                        // Otherwise.

                        else
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                    {
                        M(a, b);
                    }
                    // Otherwise.
                    else
                    {
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_embedded_statement_removes_gap_and_uses_baseline_plus_one_after_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a)

                    return;↑

                    ↓if (a) // Guard.
                            M(a, b);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;

                    if (a) // Guard.
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if
                        (a)
                        return;↑

                    ↓if // keep
                    (a)
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;

                    if // keep
                        (a)
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_guarded_open_paren_with_multiline_condition_separates_condition_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if // keep
                        (a
                            && b)
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if // keep
                        (
                            a
                            && b
                        )
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_authored_parenthesis_breaks_use_condition_and_if_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (
                            a && b
                                )
                        return;↑

                    ↓if (
                        a && b)
                        return;↑

                    ↓if (a && b
                    )
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (
                        a && b
                    )
                        return;

                    if (
                        a && b
                    )
                        return;

                    if (
                        a && b
                    )
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_condition_moves_close_paren_to_if_baseline_and_keeps_condition_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a
                        && b)
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a
                        && b
                    )
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        IndentSize = 2
    )]
    public Task Fix_multiline_condition_not_aligned_one_level_in_starts_after_open_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithIndentSize(2)
            .VerifyAsync(
                """
                class C
                {
                  void M(bool a, bool b)
                  {
                    ↓if (a
                      && b)
                      return;↑
                  }
                }
                """,
                """
                class C
                {
                  void M(bool a, bool b)
                  {
                    if (
                      a
                      && b
                    )
                      return;
                  }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_missing_whitespace_before_open_paren_keeps_multiline_condition_after_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if(a
                        && b)
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a
                        && b
                    )
                        return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_at_condition_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool condition)
                {
                    ↓if(condition)
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool condition)
                {
                    if (condition)
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_at_condition_delimiters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool condition)
                {
                    ↓if  	 (  condition  )
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool condition)
                {
                    if (condition)
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_header_starting_with_literal_keeps_opener_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                void M()
                {
                    ↓if ("""
                        a
                        """ == "a")
                        return;↑

                    ↓if ("a	b"
                        == "c")
                        return;↑
                }
            }
            """",
            """"
            class C
            {
                void M()
                {
                    if (
                        """
                        a
                        """
                        == "a"
                    )
                        return;

                    if ("a	b"
                        == "c"
                    )
                        return;
                }
            }
            """"
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BinaryExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_breaks_after_if_opener_for_binary_with_multiline_leftmost_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b, bool c)
                {
                    ↓if ((
                        a
                        || b
                    )
                        && c
                    )
                    { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b, bool c)
                {
                    if (
                        (
                            a
                            || b
                        )
                        && c
                    )
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_breaks_after_if_opener_for_multiline_delimited_conditions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool TryGet(int a, out int b)
                {
                    b = a;

                    return true;
                }

                void M(int value)
                {
                    ↓if (TryGet(
                        value,
                        out int found
                    )
                    )
                    { }↑

                    ↓if (value is not (
                        1
                        or 2
                    )
                    )
                    { }↑
                }
            }
            """,
            """
            class C
            {
                bool TryGet(int a, out int b)
                {
                    b = a;

                    return true;
                }

                void M(int value)
                {
                    if (
                        TryGet(
                            value,
                            out int found
                        )
                    )
                    { }

                    if (
                        value is not (
                            1
                            or 2
                        )
                    )
                    { }
                }
            }
            """
        );
}
