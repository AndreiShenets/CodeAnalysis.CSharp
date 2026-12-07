using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AccessorList;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AccessorListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_indexer_list_uses_host_baseline_not_continued_header_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Outer
            {
                class C
                {
                    public
                        int this[int index]
                    ↓{ get => index;
                            }↑
                }
            }
            """,
            """
            class Outer
            {
                class C
                {
                    public
                        int this[int index]
                    {
                        get => index;
                    }
                }
            }
            """
        );
}
