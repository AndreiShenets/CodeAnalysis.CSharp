using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AllowsConstraintClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AllowsConstraintClauseSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 22
        )
    ]
    public Task Fix_whole_first_constraint_moves_below_allows_after_the_clause_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : allows ref struct↑
                { }
                """,
                """
                class C<T>
                    where T
                        : allows
                            ref struct
                { }
                """
            );
}
