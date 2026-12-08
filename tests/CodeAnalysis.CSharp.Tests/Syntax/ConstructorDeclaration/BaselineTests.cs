using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class BaselineTests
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
                        { }
                    }
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(constructor))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(constructor.Modifiers[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(constructor.Identifier))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(constructor.ParameterList))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(constructor.Initializer))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(constructor.Body))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task Leading_clause_and_semicolon_use_first_header_token_baseline()
    {
        ConstructorDeclarationSyntax constructor =
            CSharpSyntaxTree.ParseFirst<ConstructorDeclarationSyntax>(
                """
                class C
                {
                    public
                        C()
                        : base()
                        => System.GC.KeepAlive(this)
                    ;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(constructor.ExpressionBody))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(constructor.SemicolonToken))
            .IsEqualTo(1u);
    }

    [Test]
    public async Task Partial_constructor_semicolons_use_declaration_baseline()
    {
        SyntaxNode root =
            CSharpSyntaxTree
                .ParseText(
                    """
                    partial class C
                    {
                        public partial C()
                            ;
                        public extern partial C()
                            ;
                    }
                    """
                )
                .GetRoot();

        ConstructorDeclarationSyntax[] constructors =
            root.DescendantNodes()
                .OfType<ConstructorDeclarationSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(constructors.Length).IsEqualTo(2);

        await Assert
            .That(baselines.GetBaseline(constructors[0].SemicolonToken))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(constructors[1].SemicolonToken))
            .IsEqualTo(1u);
    }
}
