using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ElementAccessExpression;

public class BaselineTests
{
    [Test]
    public async Task Attached_list_uses_receiver_last_line_level_and_detached_list_one_level_below_it()
    {
        BracketedArgumentListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        void M()
                        {
                            var attached =
                                items
                                    .FilterBy(value)[
                            first,
                            second
                            ];

                            var detached =
                                items // keep
                            [
                            first
                            ];
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<BracketedArgumentListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Arguments[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Arguments.GetSeparator(0)))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(lists[0].CloseBracketToken))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Arguments[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(lists[1].CloseBracketToken))
            .IsEqualTo(4u);
    }
}
