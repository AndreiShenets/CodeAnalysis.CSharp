using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeArgumentList;

public class BaselineTests
{
    [Test]
    public async Task GetIndentCount_for_attached_list_uses_name_line_entries_and_closer_levels()
    {
        TypeArgumentListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        System.Collections.Generic.Dictionary<int,
                    System.Collections.Generic.List<string
                    >> value;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeArgumentListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Arguments[0]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Arguments[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].Arguments.GetSeparator(0)))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[0].GreaterThanToken))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Arguments[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);
    }

    [Test]
    public async Task GetIndentCount_for_protected_detached_opener_continues_the_name()
    {
        TypeArgumentListSyntax[] lists =
            CSharpSyntaxTree
                .ParseText(
                    """
                    class C
                    {
                        System.Tuple<int> attached;

                        System.Tuple // guard
                    <int,
                    long> guarded;

                        public
                            System.Tuple // guard
                    <int> M() => null;
                    }
                    """
                )
                .GetRoot()
                .DescendantNodes()
                .OfType<TypeArgumentListSyntax>()
                .ToArray();

        StructuralBaselines baselines = new();

        await Assert.That(baselines.GetBaseline(lists[0]))
            .IsEqualTo(1u);

        await Assert.That(baselines.GetBaseline(lists[1]))
            .IsEqualTo(2u);

        await Assert
            .That(baselines.GetBaseline(lists[1].Arguments[0]))
            .IsEqualTo(3u);

        await Assert
            .That(baselines.GetBaseline(lists[1].GreaterThanToken))
            .IsEqualTo(2u);

        await Assert.That(baselines.GetBaseline(lists[2]))
            .IsEqualTo(3u);
    }
}
