using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Interpolation;

public class BaselineTests
{
    [Test]
    public async Task
        Separated_expression_uses_string_baseline_plus_one_and_separated_close_brace_uses_string_baseline()
    {
        InterpolatedStringExpressionSyntax text =
            CSharpSyntaxTree.ParseFirst<InterpolatedStringExpressionSyntax>(
                """
                class C
                {
                    string M(string name)
                    {
                        string value =
                            $"Value {
                                name
                            } end";

                        return value;
                    }
                }
                """
            );

        InterpolationSyntax interpolation =
            text.Contents
                .OfType<InterpolationSyntax>()
                .Single();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(text))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(interpolation.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(interpolation.CloseBraceToken))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Interpolation_on_verbatim_literal_line_uses_string_baseline()
    {
        InterpolatedStringExpressionSyntax text =
            CSharpSyntaxTree.ParseFirst<InterpolatedStringExpressionSyntax>(
                """
                class C
                {
                    string M(string name)
                    {
                        string value =
                            $@"First
                Second {
                                name
                            } end";

                        return value;
                    }
                }
                """
            );

        InterpolationSyntax interpolation =
            text.Contents
                .OfType<InterpolationSyntax>()
                .Single();

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(interpolation.Expression))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(interpolation.CloseBraceToken))
            .IsEqualTo(3u);
    }
}
