using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WhereClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_over_width_moves_condition_below_where() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

    [Test]
    [
        TestArea(
            typeof(WhereClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28
        )
    ]
    public Task Fix_joinable_unary_break_moves_condition_below_where_without_chopping_call_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                using System.Linq;

                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    object M(int[] xs) =>
                        from x in xs
                        ↓where !
                            F(x + 1, x + 2)↑
                        select x;
                }
                """,
                """
                using System.Linq;

                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    object M(int[] xs) =>
                        from x in xs
                        where
                            !F(x + 1, x + 2)
                        select x;
                }
                """
            );
}
