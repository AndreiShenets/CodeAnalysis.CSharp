using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleElement;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_separated_name_uses_element_continuation()
    {
        TupleTypeSyntax tuple =
            CSharpSyntaxTree.ParseFirst<TupleTypeSyntax>(
                """
                class C
                {
                    (
                        int
                First,
                        long Second
                    ) values;
                }
                """
            );

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(tuple.Elements[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(tuple.Elements[0].Identifier))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(tuple.Elements[1].Identifier))
            .IsEqualTo(2u);
    }
}
