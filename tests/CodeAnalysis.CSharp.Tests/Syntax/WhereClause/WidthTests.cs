using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhereClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(WhereClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_over_width_moves_condition_below_where() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var positive =
                            from item in items
                            ↓where item > 100000↑
                            select item;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var positive =
                            from item in items
                            where
                                item > 100000
                            select item;
                    }
                }
                """
            );
}
