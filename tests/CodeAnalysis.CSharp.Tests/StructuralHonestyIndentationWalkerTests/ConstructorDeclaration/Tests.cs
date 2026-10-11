using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests.ConstructorDeclaration;

public class Tests
{
    [Test]
    public async Task Partial_constructor_semicolons_use_declaration_baseline()
    {
        SyntaxNode root = CSharpSyntaxTree.ParseText(
            """
            partial class C
            {
                public partial C()
                    ;
                public extern partial C()
                    ;
            }
            """).GetRoot();
        ConstructorDeclarationSyntax[] constructors = root.DescendantNodes().OfType<ConstructorDeclarationSyntax>().ToArray();
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(constructors.Length).IsEqualTo(2);
        await Assert.That(walker.GetIndentCount(constructors[0].SemicolonToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(constructors[1].SemicolonToken)).IsEqualTo(1u);
    }
}
