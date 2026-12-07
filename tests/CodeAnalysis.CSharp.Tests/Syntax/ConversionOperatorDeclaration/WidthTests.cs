using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConversionOperatorDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.At,
            MaxLineLength = 50,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_reaching_width_limit_precedes_body_or_header_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public static implicit operator int(C x) => 0;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public static implicit operator int(C x) => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 49
        )
    ]
    public Task Fix_moves_whole_arrow_clause_one_above_limit_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int(C x) => 0;↑
                }
                """,
                """
                class C
                {
                    public static implicit operator int(C x)
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 45,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_parameter_chopping_keeps_trailing_arrow_and_separated_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    public static explicit operator string↓(C x)↑ =>
                        "An indivisible string longer than the configured limit";
                }
                """,
                """
                class C
                {
                    public static explicit operator string(
                        C x
                    ) =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_type_then_checked_keyword_move_right_to_left_while_header_line_exceeds_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static explicit operator string(C x) =>
                        "An indivisible string longer than the configured limit";↑

                    ↓public static explicit operator checked string(C x) =>
                        "An indivisible string longer than the configured limit";↑
                }
                """,
                """
                class C
                {
                    public static explicit operator
                        string(C x) =>
                            "An indivisible string longer than the configured limit";

                    public static explicit operator
                        checked
                        string(C x) =>
                            "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 24,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_type_operator_and_conversion_keyword_move_right_to_left_stopping_before_fitting_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int(C value) => 0;↑
                }
                """,
                """
                class C
                {
                    public static
                        implicit
                        operator
                        int(C value)
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_extreme_width_moves_header_parts_right_to_left_keeping_first_modifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int(C value) => 0;↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        implicit
                        operator
                        int(
                            C value
                        )
                            => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(ConversionOperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_operator_after_inline_specifier_moves_to_specifier_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class Result { }

                interface I<T> where T : I<T>
                {
                    static abstract implicit
                        operator
                        Result(T value);
                }

                class C : I<C>
                {
                    ↓static implicit I<C>.operator Result(C value) => null;↑
                }
                """,
                """
                class Result { }

                interface I<T> where T : I<T>
                {
                    static abstract implicit
                        operator
                        Result(T value);
                }

                class C : I<C>
                {
                    static implicit I<C>.
                        operator
                        Result(C value)
                        => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_overlong_line_after_parameter_opener_join_chops_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int
                        (C valueWithLongName)
                    {
                        return 0;
                    }↑
                }
                """,
                """
                class C
                {
                    public static implicit operator int(
                        C valueWithLongName
                    )
                    {
                        return 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 62
        )
    ]
    public Task Fix_overwidth_header_chops_parameter_list_before_type_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(62)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    ↓public static implicit operator Dictionary<string, int>(C source) => new();↑
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    public static implicit operator Dictionary<string, int>(
                        C source
                    )
                        => new();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_array_rank_break_moves_type_instead_of_chopping_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int
                        [](C c) => [];↑
                }
                """,
                """
                class C
                {
                    public static implicit operator
                        int[](C c)
                        => [];
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConversionOperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20
        )
    ]
    public Task Fix_moved_header_and_multiline_parameters_chop_overlong_expression_body_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static implicit operator int(
                        C a) => 1 + 2;↑
                }
                """,
                """
                class C
                {
                    public static
                        implicit
                        operator
                        int(
                            C a
                        )
                            => 1
                                + 2;
                }
                """
            );
}
