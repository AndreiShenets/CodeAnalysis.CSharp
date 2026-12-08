using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrowExpressionClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_inline_comment_and_authored_arrow_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int Inline() =>/* value */  0;

                int Trailing() =>
                    0;

                int Leading()
                    => 0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_after_arrows() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Inline ↓=>0↑;

                int Leading
                    ↓=>0↑;
            }
            """,
            """
            class C
            {
                int Inline => 0;

                int Leading
                    => 0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_trailing_arrow_removes_expression_gaps_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M() ↓=>


             0↑;
            }
            """,
            """
            class C
            {
                int M() =>
                    0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_leading_arrow_joins_multiline_expression_without_shifting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public static string
                    M<T>()
                        where T : class
                    ↓=>

                        @"first
              exact second line"↑;
            }
            """,
            """
            class C
            {
                public static string
                    M<T>()
                        where T : class
                    => @"first
              exact second line";
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarded_leading_expression_uses_one_level_below_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M()
                    ↓=> // value

                    0↑;
            }
            """,
            """
            class C
            {
                int M()
                    => // value
                        0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_trailing_arrow_multiline_comment_requires_expression_below_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M() ↓=> /* attached
             exact */ 0↑;
            }
            """,
            """
            class C
            {
                int M() => /* attached
             exact */
                    0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia =
            TriviaKind.MultilineComment
            | TriviaKind.BlockComment
    )]
    public Task Fix_leading_arrow_comment_uses_declaration_baseline_not_continued_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static
                    C()
                    ↓=> /* attached
             exact */ /* adjacent */ System.GC.KeepAlive(0)↑;
            }
            """,
            """
            class C
            {
                static
                    C()
                    => /* attached
             exact */ /* adjacent */
                        System.GC.KeepAlive(0);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_expression_moves_only_its_start_below_trailing_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M() ↓=> @"first
              exact second line"↑;
            }
            """,
            """
            class C
            {
                string M() =>
                    @"first
              exact second line";
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_for_multiline_comment_after_host_semicolon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M() => 0; /* attached
             exact */
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_after_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int P ↓=>	 0↑;
            }
            """,
            """
            class C
            {
                int P => 0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(BinaryExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_leading_arrow_breaks_before_binary_with_multiline_leftmost_operand() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(bool a, bool b, bool c)
                    ↓=> (
                        a
                        || b
                    )
                        && c↑;
            }
            """,
            """
            class C
            {
                bool M(bool a, bool b, bool c)
                    =>
                        (
                            a
                            || b
                        )
                        && c;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConditionalExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_leading_arrow_breaks_before_conditional_with_multiline_leading_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(bool a, bool b, int value)
                    => ↓a
                        && b
                        ? value
                        : 0↑;

                int N(bool a, bool b, int value)
                    ↓=> (
                        a
                        && b
                    )
                        ? value
                        : 0↑;
            }
            """,
            """
            class C
            {
                int M(bool a, bool b, int value)
                    => a
                        && b
                            ? value
                            : 0;

                int N(bool a, bool b, int value)
                    =>
                        (
                            a
                            && b
                        )
                            ? value
                            : 0;
            }
            """
        );
}
