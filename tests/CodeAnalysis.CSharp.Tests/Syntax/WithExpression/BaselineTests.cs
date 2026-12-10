using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WithExpression;

public class BaselineTests
{
    [Test]
    public async Task Separated_initializer_uses_with_baseline()
    {
        WithExpressionSyntax with =
            CSharpSyntaxTree.ParseFirst<WithExpressionSyntax>(
                """
                record R(int A);

                class C
                {
                    static R Seed = new(1);

                    R value =
                        Seed with
                            {
                    A = 1
                            };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(with))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(with.Initializer))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Separated_with_after_single_line_receiver_and_its_initializer_use_continuation_baseline()
    {
        WithExpressionSyntax with =
            CSharpSyntaxTree.ParseFirst<WithExpressionSyntax>(
                """
                record R(int A);

                class C
                {
                    static R Seed = new(1);

                    R value =
                        Seed
                with
                {
                    A = 1
                };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(with))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(with.WithKeyword))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(with.Initializer))
            .IsEqualTo(2u);

        StructuralBaselines nonCompat = new(dotnetFormatCompatibility: false);

        await Assert.That(nonCompat.GetBaseline(with.Initializer))
            .IsEqualTo(3u);
    }

    [Test]
    public async Task Separated_with_after_multiline_receiver_and_its_initializer_use_continuation_baseline()
    {
        WithExpressionSyntax with =
            CSharpSyntaxTree.ParseFirst<WithExpressionSyntax>(
                """
                record R(int A);

                class C
                {
                    static R Create(int a) => new(a);

                    R value =
                        Create(
                            1
                        )
                with
                {
                    A = 1
                };
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(with))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(with.WithKeyword))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(with.Initializer))
            .IsEqualTo(2u);

        StructuralBaselines nonCompat = new(dotnetFormatCompatibility: false);

        await Assert.That(nonCompat.GetBaseline(with.Initializer))
            .IsEqualTo(3u);
    }
}
