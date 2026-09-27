using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ExtensionDeclaration;

public class Tests
{
    [Test]
    public async Task GetIndentCount_for_constraints_on_unnamed_extension_header()
    {
        TypeParameterConstraintClauseSyntax node =
            CSharpSyntaxTree.ParseFirst<TypeParameterConstraintClauseSyntax>(
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    {
                        public bool IsPresent => value is not null;
                    }
                }
                """
            );

        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(node)).IsEqualTo(2u);
    }
}
