#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnsafeExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_content_uses_baseline_plus_one_and_separated_close_paren_uses_unsafe_baseline()
    {
        UnsafeExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<UnsafeExpressionSyntax>(
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M()
                    {
                        return unsafe (
                            *a || *b
                        );
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(expression.Expression))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(expression.CloseParenToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Guarded_open_paren_uses_baseline_plus_one_and_parentheses_use_that_level()
    {
        UnsafeExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<UnsafeExpressionSyntax>(
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M() =>
                        unsafe // why
                            (
                                *a || *b
                            );
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(expression.OpenParenToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(expression.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(expression.CloseParenToken))
            .IsEqualTo(3u);
    }
}
