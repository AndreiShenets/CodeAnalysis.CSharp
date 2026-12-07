using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 24,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_full_line_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 23,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 22,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_full_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                delegate void D↓(int x)↑;
                """,
                """
                delegate void D(
                    int x
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_shared_suffix_width_with_preplaced_leading_arrow_is_stable_despite_unavoidable_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    public static C operator +↓(C x, C y)↑ // This explanation remains longer than the configured maximum.
                        => x;
                }
                """,
                """
                class C
                {
                    public static C operator +(
                        C x,
                        C y
                    ) // This explanation remains longer than the configured maximum.
                        => x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_normalized_indentation_is_measured_before_additional_width_reductions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    delegate void D↓(
                            int value
                            )↑;
                }
                """,
                """
                class C
                {
                    delegate void D(
                        int value
                    );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_unavoidable_parameter_width_after_chopping() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                delegate void D(
                    int deliberatelyLongParameterName
                );
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 10,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_empty_list_width_even_with_inline_comment() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(10)
            .VerifyAsync(
                """
                class C
                {
                    ~C(  /* reserved */  )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_and_overwidth_chop_parameters_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void VeryLongMethodName↓(  int x ,  int y  )↑
                    { }
                }
                """,
                """
                class C
                {
                    void VeryLongMethodName(
                        int x,
                        int y
                    )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_joinable_parameter_type_break_chops_overwidth_list_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M(System.Func
                        <int, int> callback) { }↑
                }
                """,
                """
                class C
                {
                    void M(
                        System.Func<int, int> callback
                    )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Single,
            ExplicitUniqueAttribute = "ArrowValueFirst"
        )
    ]
    public Task Fix_arrow_value_move_that_fits_keeps_parameters_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int Total(int value) => Compute(value, value, value, value, value, value, value, value, value, value, value, value, value);↑

                int Compute(params int[] values) => 0;
            }
            """,
            """
            class C
            {
                int Total(int value)
                    => Compute(value, value, value, value, value, value, value, value, value, value, value, value, value);

                int Compute(params int[] values) => 0;
            }
            """
        );

    // The line fits through the arrow, so the expression moves below it and the parameters stay compact.
    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_line_fitting_through_the_arrow_keeps_parameters_compact_while_the_expression_moves_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int M(int value) ↓=> Outer(Inner(value, value, value), Inner(value, value))↑;

                    void N()
                    {
                        int L(int v) ↓=> v + 1000000000 + 2000000000 + 3000↑;
                    }

                    int Outer(int a, int b) => a;

                    int Inner(params int[] a) => 0;
                }
                """,
                """
                class C
                {
                    int M(int value) =>
                        Outer(
                            Inner(value, value, value),
                            Inner(value, value)
                        );

                    void N()
                    {
                        int L(int v) =>
                            v
                            + 1000000000
                            + 2000000000
                            + 3000;
                    }

                    int Outer(int a, int b) => a;

                    int Inner(params int[] a) => 0;
                }
                """
            );
}
