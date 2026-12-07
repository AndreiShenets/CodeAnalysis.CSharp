using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefStructConstraint;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(RefStructConstraintSyntax),
            typeof(AllowsConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 21
        )
    ]
    public Task Fix_struct_moves_below_ref_while_the_moved_constraint_line_is_still_overlong() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(21)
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
                            ref
                            struct
                { }
                """
            );
}
