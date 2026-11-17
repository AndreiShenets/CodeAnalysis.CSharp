using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(RecursivePatternSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_compact_clause_starting_its_own_line_below_type_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
            }

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        P
                        ↓{ A: 1 }↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class P
            {
                public int A;
            }

            class C
            {
                string M(object o) =>
                    o switch
                    {
                        P
                        {
                            A: 1
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );
}
