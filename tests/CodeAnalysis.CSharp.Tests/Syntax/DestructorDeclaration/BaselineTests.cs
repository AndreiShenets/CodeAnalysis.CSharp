using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DestructorDeclaration;

public class BaselineTests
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

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(destructor))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(destructor.Modifiers[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(destructor.TildeToken))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(destructor.ParameterList))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(destructor.Body))
            .IsEqualTo(2u);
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

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(destructor.ExpressionBody))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(destructor.SemicolonToken))
            .IsEqualTo(1u);
    }
}
