using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LiteralExpression;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(ParenthesizedLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_lambda_body_move_aligns_raw_string_with_moved_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                System.Func<string> F ↓= () => """
                    a
                    """↑;
            }
            """",
            """"
            class C
            {
                System.Func<string> F =
                    () =>
                        """
                        a
                        """;
            }
            """"
        );
}
