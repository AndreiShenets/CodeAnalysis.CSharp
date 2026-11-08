using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParameterList;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 24,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_full_line_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 23,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_full_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                delegate void D(int x);
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 22,
        Items = ItemCount.Single
    )]
    public Task Fix_full_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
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
    )]
    public Task Fix_shared_suffix_width_with_preplaced_leading_arrow_is_stable_despite_unavoidable_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [Skip("Needs one-pass width-aware WillBeMultiline prediction from the lambda to its parameter list (#37, PR #425).")]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 28,
        Items = ItemCount.Single
    )]
    public Task Fix_lambda_list_width_includes_preceding_text_on_embedded_statement_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> f;

                    void M()
                    {
                        if (true)
                            f = ↓(int x)↑ => x;
                    }
                }
                """,
                """
                class C
                {
                    System.Func<int, int> f;

                    void M()
                    {
                        if (true)
                            f =
                                (
                                    int x
                                ) => x;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Single
    )]
    public Task Fix_normalized_indentation_is_measured_before_additional_width_reductions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Single
    )]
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
    [TestArea(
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
    )]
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
}
