using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ExpressionStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_overwidth_expression_without_statement_owned_reductions() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        _ = "An expression interior remains unchanged even when it exceeds the line limit";
                    }
                }
                """
            );
}
