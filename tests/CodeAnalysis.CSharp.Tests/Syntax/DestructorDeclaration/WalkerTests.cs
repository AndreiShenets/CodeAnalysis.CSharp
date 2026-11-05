using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DestructorDeclaration;

public class WalkerTests
{
    [Test]
    public async Task Continued_tilde_and_list_do_not_change_block_baseline()
    {
        DestructorDeclarationSyntax destructor =
            CSharpSyntaxTree.ParseFirst<DestructorDeclarationSyntax>(
                """
                class Outer
                {
                    class C
                    {
                        [System.Obsolete]
                        unsafe
                            ~C()
                        { }
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(destructor)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(destructor.Modifiers[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(destructor.TildeToken)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(destructor.ParameterList)).IsEqualTo(3u);
        await Assert.That(walker.GetIndentCount(destructor.Body)).IsEqualTo(2u);
    }

    [Test]
    public async Task Leading_clause_uses_continuation_and_semicolon_uses_declaration_baseline()
    {
        DestructorDeclarationSyntax destructor =
            CSharpSyntaxTree.ParseFirst<DestructorDeclarationSyntax>(
                """
                class C
                {
                    unsafe
                        ~C()
                        => System.GC.KeepAlive(this)
                    ;
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(destructor.ExpressionBody)).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(destructor.SemicolonToken)).IsEqualTo(1u);
    }
}
