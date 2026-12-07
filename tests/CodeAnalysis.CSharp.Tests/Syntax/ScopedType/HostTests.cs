using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ScopedType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ScopedTypeSyntax),
            typeof(ForEachStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_foreach_section_scoped_type_continues_one_level_beyond_the_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.Span<int> values)
                {
                    ↓foreach (scoped
                    ref int item in values)
                        continue;↑
                }
            }
            """,
            """
            class C
            {
                void M(System.Span<int> values)
                {
                    foreach (
                        scoped
                            ref int item
                        in values
                    )
                        continue;
                }
            }
            """
        );
}
