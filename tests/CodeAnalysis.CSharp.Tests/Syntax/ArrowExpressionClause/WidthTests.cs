using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrowExpressionClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 18
    )]
    public Task No_diagnostic_for_full_line_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                class C
                {
                    int M() => 0;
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
        WidthPosition.At,
        MaxLineLength = 17
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    int M() => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 16
    )]
    public Task Fix_full_line_one_above_limit_moves_expression_not_arrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    int M() ↓=> 0↑;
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
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_constructor_expression_width_includes_host_semicolon_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    C() ↓=> System.GC.KeepAlive(0)↑; // end
                }
                """,
                """
                class C
                {
                    C() =>
                        System.GC.KeepAlive(0); // end
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 25,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_unavoidable_width_after_expression_is_separated() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    string M() =>
                        "An indivisible string longer than the configured limit";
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
        WidthPosition.Above,
        MaxLineLength = 20
    )]
    public Task Fix_leading_join_is_not_undone_when_pair_remains_unavoidably_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    string M()
                        ↓=>
                            "An indivisible string longer than the configured limit"↑;
                }
                """,
                """
                class C
                {
                    string M()
                        => "An indivisible string longer than the configured limit";
                }
                """
            );
}
