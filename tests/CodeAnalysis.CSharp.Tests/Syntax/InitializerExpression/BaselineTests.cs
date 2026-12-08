using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InitializerExpression;

public class BaselineTests
{
    [Test]
    public async Task Body_braces_use_host_baseline_while_entries_and_commas_use_one_more_level()
    {
        InitializerExpressionSyntax initializer =
            CSharpSyntaxTree.ParseFirst<InitializerExpressionSyntax>(
                """
                class C
                {
                    object value =
                        new System.Collections.Generic.List<int>
                            {
                1
                ,
                2
                            };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(initializer))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(initializer.OpenBraceToken))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(initializer.Expressions[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(initializer.Expressions.GetSeparator(0)))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(initializer.Expressions[1]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(initializer.CloseBraceToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Value_and_entry_bodies_use_one_level_beyond_their_host()
    {
        InitializerExpressionSyntax[] initializers =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class Inner
                    {
                        public int X { get; set; }
                    }

                    class P
                    {
                        public Inner Inner { get; } = new();
                    }

                    class C
                    {
                        int[] array =
                    { 1 };

                        object map =
                            new System.Collections.Generic.Dictionary<int, int>
                            {
                    { 1, 2 }
                            };

                        object nested =
                            new P
                            {
                                Inner =
                    {
                    X = 1
                    }
                            };
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<InitializerExpressionSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(initializers[0]))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(initializers[2]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(initializers[4]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(initializers[4].Expressions[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(initializers[4].CloseBraceToken))
            .IsEqualTo(4u);
    }
}
