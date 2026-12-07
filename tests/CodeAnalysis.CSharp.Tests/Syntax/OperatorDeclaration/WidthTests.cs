using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 41,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attribute_separation_satisfies_width_before_body_or_header_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public static C operator -(C x) => x;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public static C operator -(C x) => x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_parameter_chopping_keeps_trailing_arrow_and_separated_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    public static string operator -↓(C x)↑ =>
                        "An indivisible string longer than the configured limit";
                }
                """,
                """
                class C
                {
                    public static string operator -(
                        C x
                    ) =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_operator_token_then_keyword_move_with_trailing_arrow_when_chopping_is_insufficient() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static string operator -(C x) =>
                        "An indivisible string longer than the configured limit";↑
                }
                """,
                """
                class C
                {
                    public static string
                        operator
                        -(C x) =>
                            "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PredefinedTypeSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_header_parts_move_right_to_left_until_parameters_fit_without_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static string operator -(C x) =>
                        "An indivisible string longer than the configured limit";↑
                }
                """,
                """
                class C
                {
                    public static
                        string
                        operator
                        -(C x) =>
                            "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 41
        )
    ]
    public Task No_diagnostic_for_compact_arrow_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                class C
                {
                    public static C operator -(C x) => x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_moves_whole_arrow_clause_one_above_limit_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static C operator -(C x) => x;↑
                }
                """,
                """
                class C
                {
                    public static C operator -(C x)
                        => x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_movement_satisfies_width_without_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public void operator ++() { }↑
                }
                """,
                """
                class C
                {
                    public void operator ++()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 45,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_unavoidable_expression_width_on_a_separate_body_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                class C
                {
                    public static string operator -(C x) =>
                        "An indivisible string longer than the configured limit";
                }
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
            Items = ItemCount.Single
        )
    ]
    public Task Fix_parameter_chopping_after_body_movement_stops_before_operator_component_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public void operator +=(C anotherValueToAdd) { }↑
                }
                """,
                """
                class C
                {
                    public void operator +=(
                        C anotherValueToAdd
                    )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_operator_token_checked_and_operator_keywords_move_one_part_per_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class ResultWithLongName { }

                class C
                {
                    ↓public static ResultWithLongName operator -(C value)
                        => null;↑

                    ↓public static ResultWithLongName operator checked -(C value)
                        => null;↑
                }
                """,
                """
                class ResultWithLongName { }

                class C
                {
                    public static ResultWithLongName
                        operator
                        -(C value)
                        => null;

                    public static ResultWithLongName
                        operator
                        checked
                        -(C value)
                        => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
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
                class R { }

                class C
                {
                    ↓public static R operator -(C value)
                        => null;↑
                }
                """,
                """
                class R { }

                class C
                {
                    public
                        static
                        R
                        operator
                        -(
                            C value
                        )
                            => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_operator_after_inline_specifier_moves_to_specifier_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class ResultWithAVeryLongName { }

                interface I<T> where T : I<T>
                {
                    static abstract
                        ResultWithAVeryLongName
                        operator -(T value);
                }

                class C : I<C>
                {
                    ↓static ResultWithAVeryLongName I<C>.operator -(C value) => null;↑
                }
                """,
                """
                class ResultWithAVeryLongName { }

                interface I<T> where T : I<T>
                {
                    static abstract
                        ResultWithAVeryLongName
                        operator -(T value);
                }

                class C : I<C>
                {
                    static ResultWithAVeryLongName I<C>.
                        operator
                        -(C value)
                        => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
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
    public Task Fix_authored_return_type_break_still_lets_modifiers_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static unsafe extern
                        C
                        operator -(C x);↑
                }
                """,
                """
                class C
                {
                    public static unsafe
                        extern
                        C
                        operator -(C x);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            ExplicitUniqueAttribute = "Parameter opener join precedes width"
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
                    ↓public static C operator +
                        (C left, C right)
                    {
                        return left;
                    }↑
                }
                """,
                """
                class C
                {
                    public static C operator +(
                        C left,
                        C right
                    )
                    {
                        return left;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Multiple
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
                    ↓public static int operator +(
                        C a, C b) => 1 + 2;↑
                }
                """,
                """
                class C
                {
                    public static
                        int
                        operator
                        +(
                            C a,
                            C b
                        )
                            => 1
                                + 2;
                }
                """
            );
}
