using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LiteralExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_overwidth_content_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """"
                class C
                {
                    string F =
                        """
                        content line far longer than the configured maximum line length
                        """;
                }
                """"
            );

    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_shift_right_accepts_content_line_becoming_overwidth() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """"
                class C
                {
                    string F =
                        ↓"""
                content that fits until it shifts
                """↑;
                }
                """",
                """"
                class C
                {
                    string F =
                        """
                        content that fits until it shifts
                        """;
                }
                """"
            );
}
