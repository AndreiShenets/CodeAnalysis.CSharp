using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_terminator() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_joins_whitespace_only_terminator_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓System.Console.WriteLine()

                            ;↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_guarded_terminator_and_comment_use_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓System.Console.WriteLine() // keep
                            /* terminator */ ;↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine() // keep
                    /* terminator */
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joins_terminator_after_unchanged_multiline_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓_ =
                        1
                            ;↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    _ =
                        1;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_guarded_terminator_at_statement_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine() // keep
                    /* terminator */
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_expression_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓System.Console.WriteLine() 	;↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Console.WriteLine();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_semicolon_break_adds_no_blank_line_after_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        ↓M(1)
                            ;↑
                        M(0);
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        M(1);
                        M(0);
                    }
                }
                """
            );
}
