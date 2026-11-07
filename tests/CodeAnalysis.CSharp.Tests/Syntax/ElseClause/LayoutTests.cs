using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElseClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ElseClauseSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_chopped_else_bodies_and_inline_else_if() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;
                    else if (b)
                    {
                    }
                    else
                        M(a, b);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ElseClauseSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_else_bodies_always_chop_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;
                    ↓else return;↑

                    if (a)
                        return;
                    ↓else { }↑

                    if (a)
                        return;
                    ↓else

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
                        return;
                    else
                        return;

                    if (a)
                        return;
                    else
                    { }

                    if (a)
                        return;
                    else
                    {
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ElseClauseSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whitespace_only_else_if_breaks_join_and_chain_links_keep_first_if_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;
                    ↓else
                    if (b)
                    {
                        M(a, b);
                    }
                    else
                    if (a)
                        return;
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
                        return;
                    else if (b)
                    {
                        M(a, b);
                    }
                    else if (a)
                        return;
                    else
                    {
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ElseClauseSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_comment_guarded_nested_if_uses_else_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;
                    ↓else // Fallback.
                    if (b)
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
                    else // Fallback.
                        if (b)
                            return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ElseClauseSyntax),
        typeof(EmptyStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_empty_statement_body_joins_header_but_comment_keeps_it_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        return;
                    ↓else

                        ;↑

                    if (a)
                        return;
                    ↓else // Skip.
                    ;↑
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
                    else;

                    if (a)
                        return;
                    else // Skip.
                        ;
                }
            }
            """
        );
}
