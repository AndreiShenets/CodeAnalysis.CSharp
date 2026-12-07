using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GroupClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 38
        )
    ]
    public Task Fix_over_width_moves_by_part_below_group() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var groups =
                            from item in items
                            ↓group item by item % 100000↑;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var groups =
                            from item in items
                            group item
                                by item % 100000;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Anonymous object key moves in one pass"
        )
    ]
    public Task Fix_anonymous_object_key_braces_follow_new_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var groups ↓= from item in items group item by new { Key = item, Other = item }↑;
                    }
                }
                """,
                """
                using System.Linq;

                class C
                {
                    void M(int[] items)
                    {
                        var groups =
                            from item in items
                            group item
                                by
                                    new
                                    {
                                        Key = item,
                                        Other = item
                                    };
                    }
                }
                """
            );
}
