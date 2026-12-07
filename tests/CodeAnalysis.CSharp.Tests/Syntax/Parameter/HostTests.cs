using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_ref_parameter_type_continues_below_modifier_after_method_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void Method(
                 ref
                  int value
                 ) { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        Method(
                            ref
                                int value
                        )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_indexer_parameter_uses_bracketed_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                int this[
                    ↓[In] in
                int index↑
                ]
                    => index;
            }
            """,
            """
            using System.Runtime.InteropServices;

            class C
            {
                int this[
                    [In]
                    in
                        int index
                ]
                    => index;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(ParenthesizedLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_lambda_parameter_uses_expression_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        (
                            ↓[In] int
                        x↑
                        )
                            => x;
                }
            }
            """,
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M()
                {
                    System.Func<int, int> f =
                        (
                            [In]
                            int
                                x
                        )
                            => x;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_parameters_without_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int first, __arglist)
                {
                    System.Func<int, int> f = x => x;
                    System.Func<int, int, int> g = (x, y) => x + y;
                }
            }
            """
        );
}
