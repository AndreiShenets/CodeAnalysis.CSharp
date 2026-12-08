using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedLambdaExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_overlong_compact_arrow_body_moves_before_parameter_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            ↓(int value) => value + 100000000↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            (int value)
                                => value + 100000000;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 45,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_compact_arrow_body_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int, int> f =
                            (int value) => value + 100000000;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 37,
        Items = ItemCount.Empty
    )]
    public Task Fix_attribute_sequence_splits_for_width_before_arrow_body_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            ↓[System.Obsolete] () => 0↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            [System.Obsolete]
                            () => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 38,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_compact_attributed_lambda_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<int> f =
                            [System.Obsolete] () => 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Empty
    )]
    public Task Fix_overlong_compact_block_body_moves_below_header_before_parameter_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Action<int, int> f =
                            ↓(int first, int second) => { }↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Action<int, int> f =
                            (int first, int second) =>
                            { };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 43,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_compact_block_body_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Action<int, int> f =
                            (int first, int second) => { };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty
    )]
    public Task Fix_parameter_list_moves_after_arrow_when_empty_list_cannot_chop() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    Func<int> f =
                        ↓static int () => 0↑;
                }
                """,
                """
                using System;

                class C
                {
                    Func<int> f =
                        static int
                            ()
                                => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 20
    )]
    public Task Fix_overwidth_static_lambda_in_return_places_parameters_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    ↓Func<int, int, int> M()
                    {
                        return static (int a, int b) => a + b;
                    }↑
                }
                """,
                """
                using System;

                class C
                {
                    Func<
                        int,
                        int,
                        int
                    >
                        M()
                    {
                        return static
                            (
                                int a,
                                int b
                            )
                                => a
                                    + b;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 24,
        ExplicitUniqueAttribute = "ReturnType"
    )]
    public Task Fix_overwidth_lambda_keeps_return_type_with_parameters_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    ↓Func<int, int, int> M()
                    {
                        return static int (int first, int second) => first + second;
                    }↑
                }
                """,
                """
                using System;

                class C
                {
                    Func<int, int, int>
                        M()
                    {
                        return static
                            int (
                                int first,
                                int second
                            )
                                => first
                                    + second;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(ReturnStatementSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 34
    )]
    public Task Fix_multiline_static_lambda_in_return_places_parameters_at_opener_level_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int, int, int> M()
                    {
                        return ↓static (int a, int b
                            ) => a + b↑;
                    }
                }
                """,
                """
                class C
                {
                    System.Func<int, int, int> M()
                    {
                        return static (
                            int a,
                            int b
                        )
                            => a + b;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 15
    )]
    public Task Fix_overwidth_lambda_with_return_type_moves_predicted_multiline_parameters_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Func<
                            int,
                            int
                        >
                            f =
                                ↓int (int x) => x↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Func<
                            int,
                            int
                        >
                            f =
                                int
                                    (
                                        int x
                                    )
                                        => x;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParenthesizedLambdaExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single
    )]
    public Task Fix_attributed_lambda_over_50_splits_attribute() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                class C
                {
                    Func<int, int> f ↓= [Obsolete("Long enough to exceed 50")] (int x) => x↑;
                }
                """,
                """
                using System;

                class C
                {
                    Func<int, int> f =
                        [Obsolete("Long enough to exceed 50")]
                        (int x) => x;
                }
                """
            );
}
