using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LabeledStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(LabeledStatementSyntax),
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
    public Task No_diagnostic_for_labels_on_their_own_lines_one_level_left() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    n--;

                retry:
                    n++;

                again: // try again
                    n++;

                a_really_long_label:
                    M(n);

                first:
                second:
                    M(n);

                end:
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LabeledStatementSyntax),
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
    public Task Fix_label_moves_one_level_left_colon_break_joins_and_statement_keeps_statement_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                ↓{
                    n--;

                    retry
                        :
                            n++;

            again: // try again
                    n++;

                        first:
                    second:
                    M(n);
                }↑
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    n--;

                retry:
                    n++;

                again: // try again
                    n++;

                first:
                second:
                    M(n);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LabeledStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_inline_statements_and_chains_chop_after_every_label() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                ↓done: M(n);↑

                ↓a: b: M(n);↑

                ↓end:;↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                done:
                    M(n);

                a:
                b:
                    M(n);

                end:
                    ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LabeledStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            IndentStyle = Indentation.Tab
        )
    ]
    public Task Fix_tab_indented_label_uses_one_tab_less_than_statements() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                class C
                {
                	void M(int n)
                	↓{
                		retry:
                		n++;

                		done:
                			M(n);
                	}↑
                }
                """,
                """
                class C
                {
                	void M(int n)
                	{
                	retry:
                		n++;

                	done:
                		M(n);
                	}
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(LabeledStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                ↓done 	:
                    M(n);↑

                ↓end  :
                    ;↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                done:
                    M(n);

                end:
                    ;
                }
            }
            """
        );
}
