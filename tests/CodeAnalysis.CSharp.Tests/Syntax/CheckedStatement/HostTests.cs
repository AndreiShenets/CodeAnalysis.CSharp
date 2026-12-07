using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CheckedStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(CheckedStatementSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_checked_nested_in_unbraced_while_places_block_at_its_embedded_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    while (a)
                        ↓checked { }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    while (a)
                        checked
                        { }
                }
            }
            """
        );
}
