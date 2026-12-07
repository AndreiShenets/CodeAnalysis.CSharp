using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CheckedStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CheckedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_checked_and_unchecked_blocks_on_their_own_line() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    checked
                    { }

                    unchecked
                    {
                        x++;
                    }

                    checked // keep
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CheckedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_compact_and_attached_blocks_always_start_their_own_line_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    ↓unchecked { }↑

                    ↓checked { /* note */ }↑

                    ↓unchecked {
                        x++;
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    unchecked
                    { }

                    checked
                    { /* note */ }

                    unchecked
                    {
                        x++;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CheckedStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_block_start_removes_gaps_and_standalone_comment_uses_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int x)
                {
                    ↓checked


                        // Body.

                        {
                        x++;
                    }↑

                    ↓unchecked

                        { }↑
                }
            }
            """,
            """
            class C
            {
                void M(int x)
                {
                    checked
                    // Body.
                    {
                        x++;
                    }

                    unchecked
                    { }
                }
            }
            """
        );
}
