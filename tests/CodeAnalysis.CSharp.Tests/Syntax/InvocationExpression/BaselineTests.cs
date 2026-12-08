using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InvocationExpression;

public class BaselineTests
{
    [Test]
    public async Task Protected_opener_continues_the_callee_last_line()
    {
        ArgumentListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        void M(int value)
                        {
                            System.Math.Abs // guard
                            (value);

                            value
                                .CompareTo // guard
                            (
                            value
                            );
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ArgumentListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(3u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(4u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Arguments[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(lists[1].CloseParenToken))
            .IsEqualTo(4u);
    }

    [Test]
    public async Task Attached_list_continues_the_line_where_a_continued_callee_ends()
    {
        ArgumentListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        void M(int value)
                        {
                            var result =
                                service
                                    .GetClients(
                            value
                            )
                                    ?.GetValue(
                            value
                            );

                            System.Math.Abs(
                            value
                            );
                        }
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<ArgumentListSyntax>()
                .ToArray();

        ArgumentListSyntax clients = lists[0];
        ArgumentListSyntax value = lists[1];
        ArgumentListSyntax abs = lists[2];

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(clients))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(clients.Arguments[0]))
            .IsEqualTo(5u);

        await Assert
            .That(baselines.GetBaseline(clients.CloseParenToken))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(value))
            .IsEqualTo(4u);

        await Assert.That(baselines.GetBaseline(value.Arguments[0]))
            .IsEqualTo(5u);

        await Assert.That(baselines.GetBaseline(abs))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(abs.Arguments[0]))
            .IsEqualTo(3u);
    }
}
