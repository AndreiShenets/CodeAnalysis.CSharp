using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleElement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 49
        )
    ]
    public Task No_diagnostic_for_element_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                class C
                {
                    (
                        System.Threading.CancellationToken Token,
                        int Count
                    )
                        pair;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 48
        )
    ]
    public Task Fix_element_line_one_above_width_limit_moves_name_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                class C
                {
                    (
                        ↓System.Threading.CancellationToken Token↑,
                        int Count
                    )
                        pair;
                }
                """,
                """
                class C
                {
                    (
                        System.Threading.CancellationToken
                            Token,
                        int Count
                    )
                        pair;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_tuple_chop_precedes_still_overlong_element_name_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓(System.Threading.CancellationToken CancellationToken, int Count)↑
                        pair;
                }
                """,
                """
                class C
                {
                    (
                        System.Threading.CancellationToken
                            CancellationToken,
                        int Count
                    )
                        pair;
                }
                """
            );
}
