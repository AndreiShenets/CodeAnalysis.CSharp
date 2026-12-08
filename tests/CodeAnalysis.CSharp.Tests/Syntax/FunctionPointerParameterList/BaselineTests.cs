using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameterList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_entries_and_commas_uses_opener_line_plus_one_and_closer_opener_line()
    {
        FunctionPointerParameterListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    unsafe class C
                    {
                        delegate*<
                    int
                    ,
                    void
                                > attached;

                        delegate* // keep
                            <
                    int,
                    void
                    > guarded;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<FunctionPointerParameterListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Parameters[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Parameters[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
    }
}
