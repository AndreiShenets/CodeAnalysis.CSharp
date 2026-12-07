using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SimpleLambdaExpression;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_overlong_arrow_body_after_narrow_left_part() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> f =
                        xx => ((((((((((xx))))))))));
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(SimpleLambdaExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_overlong_compact_block_body_moves_below_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    System.Action<int> f =
                        ↓static parameterWithLongName => { }↑;
                }
                """,
                """
                class C
                {
                    System.Action<int> f =
                        static parameterWithLongName =>
                        { };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(SimpleLambdaExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 44,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_block_body_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    System.Action<int> f =
                        static parameterWithLongName => { };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_parameter_moves_after_arrow_and_accepts_unavoidable_overlong_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    Func<int, int> f =
                        ↓static parameterWithLongName => 0↑;
                }
                """,
                """
                using System;

                class C
                {
                    Func<int, int> f =
                        static
                            parameterWithLongName
                                => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 35
        )
    ]
    public Task Fix_excess_spacing_keeps_left_part_width_for_arrow_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int> M()
                    {
                        return ↓x  => VeryLongMethodName(x)↑;
                    }

                    static int VeryLongMethodName(
                        int x
                    )
                        => x;
                }
                """,
                """
                class C
                {
                    System.Func<int, int> M()
                    {
                        return x
                            => VeryLongMethodName(
                                x
                            );
                    }

                    static int VeryLongMethodName(
                        int x
                    )
                        => x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SimpleLambdaExpressionSyntax),
            typeof(ParenthesizedExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_body_break_keeps_lambda_on_one_line_in_chopped_argument() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void Use(System.Func<bool, bool> f)
                    { }

                    void M()
                    {
                        Use↓((System.Func<bool, bool>)(x => !
                            x))↑;
                    }
                }
                """,
                """
                class C
                {
                    void Use(System.Func<bool, bool> f)
                    { }

                    void M()
                    {
                        Use(
                            (System.Func<bool, bool>)(
                                x => !x
                            )
                        );
                    }
                }
                """
            );
}
