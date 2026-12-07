using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousObjectMemberDeclarator;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 46,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_member_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(46)
            .VerifyAsync(
                """
                class C
                {
                    object item =
                        new
                        {
                            Name = "A deliberately long value"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 45,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_overlong_anonymous_member_moves_expression_below_name_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    object item =
                        new
                        {
                            ↓Name = "A deliberately long value"↑
                        };
                }
                """,
                """
                class C
                {
                    object item =
                        new
                        {
                            Name =
                                "A deliberately long value"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 43,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_overlong_value_after_narrow_name_even_when_moving_would_fit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    object item =
                        new
                        {
                            Id = "A deliberately long value"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 45,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_overlong_anonymous_member_expression_after_authored_leading_equals() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    object item =
                        new
                        {
                            Name
                                = "A deliberately longer value"
                        };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            typeof(AnonymousObjectCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_separated_value() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    object item =
                        new
                        {
                            Name =
                                "A deliberately long value"
                        };
                }
                """
            );
}
