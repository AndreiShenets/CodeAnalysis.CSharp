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
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_labels_one_level_left_with_inline_and_separated_statements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                    n--;

                retry:
                    n++;

                    if (n < 5)
                        goto retry;

                    if (n > 7)
                        goto done;

                    if (n > 9)
                        goto end;

                done: M(n);
                end:;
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
        Items = ItemCount.Multiple
    )]
    public Task Fix_label_moves_one_level_left_colon_break_joins_and_separated_statement_keeps_statement_level() =>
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

                    if (n < 5)
                        goto retry;

                    if (n > 7)
                        goto done;

                    if (n > 9)
                        goto end;

                        done: M(n);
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

                    if (n < 5)
                        goto retry;

                    if (n > 7)
                        goto done;

                    if (n > 9)
                        goto end;

                done: M(n);
                end:;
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
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_comment_keeps_colon_on_its_own_line_at_label_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int n)
                {
                ↓retry // keep
                : n++;↑

                    if (n < 5)
                        goto retry;
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                retry // keep
                    : n++;

                    if (n < 5)
                        goto retry;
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
                    if (n > 7)
                        goto done;

                    if (n > 9)
                        goto end;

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
                    if (n > 7)
                        goto done;

                    if (n > 9)
                        goto end;

                done: M(n);
                end:;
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
                    if (n > 7)
                        goto done;

                ↓done:M(n);↑
                }
            }
            """,
            """
            class C
            {
                void M(int n)
                {
                    if (n > 7)
                        goto done;

                done: M(n);
                }
            }
            """
        );
}
