using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ContinueStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ContinueStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_compact_and_guarded_terminators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            continue;
                        }

                        continue // keep
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ContinueStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_whitespace_only_terminator_break_joins_but_comment_keeps_terminator_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            ↓continue
                                ;↑
                        }

                        ↓continue // keep
                                ;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            continue;
                        }

                        continue // keep
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ContinueStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_before_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    while (true)
                    {
                        ↓continue 	;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    while (true)
                    {
                        continue;
                    }
                }
            }
            """
        );
}
