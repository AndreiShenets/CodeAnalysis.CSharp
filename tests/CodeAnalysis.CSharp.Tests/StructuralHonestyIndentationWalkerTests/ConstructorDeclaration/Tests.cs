using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ConstructorDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public async Task Continued_name_does_not_change_block_or_terminator_baseline()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class Outer
                {
                    class C
                    {
                        [System.Obsolete]
                        public
                            C(int value)
                            : base()
                        { return; }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(constructor)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(constructor.Modifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(constructor.Identifier)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(constructor.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(constructor.Initializer!)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(constructor.Body!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(constructor.Body!.Statements[0])).IsEqualTo(3u);
    }

    [Test]
    public async Task Leading_arrow_and_protected_expression_use_first_header_token_baseline()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class C
                {
                    public
                        C()
                        : base()
                        => // expression
                            System.GC.KeepAlive(this)
                    ;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(constructor.ExpressionBody!)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(constructor.ExpressionBody!.ArrowToken)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(constructor.ExpressionBody.Expression)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(constructor.SemicolonToken)).IsEqualTo(1u);
    }

    [Test]
    public async Task Partial_constructor_semicolons_use_declaration_baseline()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText(
                """
                partial class C
                {
                    public partial C()
                        ;
                    public extern partial C()
                        ;
                }
                """
            ).GetRoot();

        ConstructorDeclarationSyntax[] constructors = root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(constructors.Length).IsEqualTo(2);
        await Assert.That(walker.GetIndentCount(constructors[0].SemicolonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(constructors[1].SemicolonToken)).IsEqualTo(1u);
    }
}
