using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LabeledStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_labels_moved_left_by_whole_levels_with_padded_inline_statements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    n--;

            retry:
                    n++;

            done:   M(n);
                x:  M(n);

            again: // try again
                    n++;

            a: b:   M(n);

            first:
            second: M(n);

            end:    ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_labels_move_left_by_whole_levels_pad_inline_statements_and_colon_break_joins() =>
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

                        done: M(n);
            x: M(n);

                    again: // try again
                    n++;

                    a: b: M(n);

                    first:
                        second: M(n);

                    end:;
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

            done:   M(n);
                x:  M(n);

            again: // try again
                    n++;

            a: b:   M(n);

            first:
            second: M(n);

            end:    ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_label_chain_that_does_not_fit_chops_to_column_zero_and_statement_starts_its_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                ↓{
                    a_really_long_label: M(n);

                    a_long_one: b_long_one: M(n);

                    first: second_long_one: M(n);
                }↑
            }
            """,
            """
            class C
            {
                void M(int n)
                {
            a_really_long_label:
                    M(n);

            a_long_one:
            b_long_one:
                    M(n);

            first:
            second_long_one:
                    M(n);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        IndentStyle = Indentation.Tab
    )]
    public Task Fix_tab_indented_labels_move_left_by_tabs_and_pad_with_spaces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithIndentStyle("tab")
            .VerifyAsync(
                """
                class C
                {
                	void M(int n)
                	↓{
                		retry:
                		n++;

                		done: M(n);
                		x: M(n);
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

                done:   M(n);
                	x:  M(n);
                	}
                }
                """
            );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
            ↓done 	:  M(n);↑
            ↓end: ;↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
            done:   M(n);
            end:    ;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LabeledStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_after_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
            ↓done:M(n);↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
            done:   M(n);
                }
            }
            """
        );
}
