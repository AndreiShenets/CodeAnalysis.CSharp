using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ThrowStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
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
    public Task No_diagnostic_for_overwidth_value_without_break_after_throw() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        throw new System.Collections.Generic.KeyNotFoundException();
                    }
                }
                """
            );
}
