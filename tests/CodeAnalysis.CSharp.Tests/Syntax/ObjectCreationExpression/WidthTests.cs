using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_overlong_creation_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class VeryLongTypeNameForWidth
                {
                }

                class C
                {
                    object arguments =
                        new VeryLongTypeNameForWidth();

                    object initializer =
                        new VeryLongTypeNameForWidth { };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_overlong_initializer_moves_below_header_before_arguments_chop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class P(int a, int b)
                {
                    public int A = a + b;
                }

                class C
                {
                    object value =
                        ↓new P(1, 2) { A = 1 }↑;
                }
                """,
                """
                class P(int a, int b)
                {
                    public int A = a + b;
                }

                class C
                {
                    object value =
                        new P(1, 2)
                        {
                            A = 1
                        };
                }
                """
            );
}
