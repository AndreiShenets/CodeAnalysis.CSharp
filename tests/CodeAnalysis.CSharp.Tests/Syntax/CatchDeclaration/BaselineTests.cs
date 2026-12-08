using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchDeclaration;

public class BaselineTests
{
    [Test]
    public async Task Separated_type_close_paren_and_guarded_name_use_declaration_relative_levels()
    {
        CatchDeclarationSyntax declaration =
            CSharpSyntaxTree.ParseFirst<CatchDeclarationSyntax>(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (
                            System.Exception // keep
                                e
                        )
                        { }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(declaration))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(declaration.Type))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(declaration.Identifier))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(declaration.CloseParenToken))
            .IsEqualTo(2u);
    }
}
