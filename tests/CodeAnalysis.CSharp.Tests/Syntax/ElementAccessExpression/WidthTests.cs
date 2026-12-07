using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElementAccessExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ElementAccessExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Trivia = TriviaKind.LineComment,
            MaxLineLength = 25
        )
    ]
    public Task Fix_guarded_indexer_in_conditional_access_chops_at_binding_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    C N => this;

                    C this[uint i]
                        => this;

                    C M(C c) =>
                        c.N
                            ?.N // c
                                ↓[1234567890u]↑;
                }
                """,
                """
                class C
                {
                    C N => this;

                    C this[uint i]
                        => this;

                    C M(C c) =>
                        c.N
                            ?.N // c
                                [
                                    1234567890u
                                ];
                }
                """
            );
}
