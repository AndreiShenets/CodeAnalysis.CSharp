using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IsPatternExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_is_uses_one_more_level_and_joined_pattern_uses_its_line_baseline()
    {
        IsPatternExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<IsPatternExpressionSyntax>(
                """
                class C
                {
                    bool M(string s)
                    {
                        return s
                is {
                                Length: > 0
                            };
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(expression.IsKeyword))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(expression.Pattern))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Pattern_after_guarded_trailing_is_uses_one_more_level()
    {
        IsPatternExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<IsPatternExpressionSyntax>(
                """
                class C
                {
                    bool M(object o)
                    {
                        return o is // why
                null;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression.Pattern))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Inline_pattern_after_multiline_expression_uses_is_line_baseline()
    {
        IsPatternExpressionSyntax expression =
            CSharpSyntaxTree.ParseFirst<IsPatternExpressionSyntax>(
                """
                class C
                {
                    C Next() => this;

                    bool M(C c)
                    {
                        return c
                            .Next()
                            ?.Next() is {
                                Length: > 0
                            };
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(expression))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(expression.Pattern))
            .IsEqualTo(3u);
    }
}
