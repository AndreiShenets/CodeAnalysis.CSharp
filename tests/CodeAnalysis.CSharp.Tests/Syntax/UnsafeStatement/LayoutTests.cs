using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnsafeStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(UnsafeStatementSyntax),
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
    public Task No_diagnostic_for_unsafe_blocks_on_their_own_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        unsafe
                        { }

                        unsafe
                        {
                            int* p = null;
                        }

                        unsafe // keep
                        {
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeStatementSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓unsafe { }↑

                        ↓unsafe { /* note */ }↑

                        ↓unsafe {
                            int* p = null;
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        unsafe
                        { }

                        unsafe
                        { /* note */ }

                        unsafe
                        {
                            int* p = null;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeStatementSyntax),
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓unsafe


                            // Body.

                            {
                            int* p = null;
                        }↑

                        ↓unsafe

                            { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        unsafe
                        // Body.
                        {
                            int* p = null;
                        }

                        unsafe
                        { }
                    }
                }
                """
            );
}
