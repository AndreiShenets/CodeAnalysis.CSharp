using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryPattern;

public class BaselineTests
{
    [Test]
    public async Task Operators_use_pattern_baseline_after_line_leading_first_operand()
    {
        BinaryPatternSyntax pattern =
            CSharpSyntaxTree.ParseFirst<BinaryPatternSyntax>(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            > 0
                and < 10
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(pattern))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(pattern.OperatorToken))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Operators_align_with_leading_is()
    {
        BinaryPatternSyntax pattern =
            CSharpSyntaxTree.ParseFirst<BinaryPatternSyntax>(
                """
                class C
                {
                    bool M(int value)
                    {
                        return value
                            is > 0
                and < 10;
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(pattern.OperatorToken))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Operators_use_one_more_level_after_inline_first_operand()
    {
        BinaryPatternSyntax pattern =
            CSharpSyntaxTree.ParseFirst<BinaryPatternSyntax>(
                """
                class C
                {
                    string M(int x) =>
                        x switch
                        {
                            not (> 0
                and < 10)
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(pattern.OperatorToken))
            .IsEqualTo(4u);
    }
}
