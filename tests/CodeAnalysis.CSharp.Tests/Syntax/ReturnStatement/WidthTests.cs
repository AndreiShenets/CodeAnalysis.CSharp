using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ReturnStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ReturnStatementSyntax),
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
    public Task No_diagnostic_for_overwidth_value_without_break_after_return() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    string M()
                    {
                        return "The value stays beside the return keyword when over width";
                    }
                }
                """
            );
}
