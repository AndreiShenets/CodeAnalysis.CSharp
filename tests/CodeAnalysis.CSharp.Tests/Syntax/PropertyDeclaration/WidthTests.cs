using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_arrow_and_initializer_lines_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    public int Arrow => 12345;
                    public int P { get; } = 1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whole_compact_arrow_moves_for_suffix_width_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int P => 0;↑ // suffix
                }
                """,
                """
                class C
                {
                    public int P
                        => 0; // suffix
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_whole_multiline_arrow_moves_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public string LongName => @"first
                second";↑
                }
                """,
                """
                class C
                {
                    public string LongName
                        => @"first
                second";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 16,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_arrow_then_name_type_and_modifier_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static string Value => @"a
                b";↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        string
                        Value
                        => @"a
                b";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EqualsValueClauseSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27
        )
    ]
    public Task Fix_whole_initializer_moves_before_accessor_expansion_or_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    ↓public int P { get; } = 1;↑
                }
                """,
                """
                class C
                {
                    public int P { get; }
                        = 1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_exteriors_satisfy_width_without_expanding_lists_or_moving_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public int P { get; } = 1;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public int P { get; } = 1;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_name_move_stops_when_remaining_modifier_type_prefix_fits_exactly() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 VeryLongPropertyName
                    {
                        get;
                    }↑
                }
                """,
                """
                class C
                {
                    public static System.Int32
                        VeryLongPropertyName
                    {
                        get;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 29
        )
    ]
    public Task Fix_name_then_type_movement_preserves_preformatted_accessor_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 VeryLongPropertyName
                    {
                        get;
                    }↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Int32
                        VeryLongPropertyName
                    {
                        get;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(PropertyDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 23
        )
    ]
    public Task Fix_moves_initially_inline_specifier_and_identifier_together_without_dot_splitting() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                interface I
                {
                    int Value { get; }
                }

                class C : I
                {
                    ↓System.Int32 I.Value
                    {
                        get;
                    }↑
                }
                """,
                """
                interface I
                {
                    int Value { get; }
                }

                class C : I
                {
                    System.Int32
                        I.Value
                    {
                        get;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_exhausted_name_width_or_overlong_already_separated_expression() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    public static
                        int
                        ExceptionallyLongUnbreakablePropertyName
                    {
                        get;
                    }

                    string Text =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_owned_indentation_and_body_placement_before_header_width_measurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                                            System.Int32 Value { get; }↑
                }
                """,
                """
                class C
                {
                    public
                        System.Int32 Value
                    {
                        get;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 24
        )
    ]
    public Task Fix_authored_type_break_still_lets_modifiers_move_right_to_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal static
                        int
                        P => 0;↑
                }
                """,
                """
                class C
                {
                    protected internal
                        static
                        int
                        P => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 16
        )
    ]
    public Task Fix_authored_type_break_lets_every_modifier_after_the_first_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal static
                        int
                        P => 0;↑
                }
                """,
                """
                class C
                {
                    protected
                        internal
                        static
                        int
                        P => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 35
        )
    ]
    public Task Fix_overwidth_property_moves_initializer_then_accessor_list_then_name_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    ↓public Func<string, bool> Predicate { get; } = _ => true;↑
                }
                """,
                """
                using System;

                class C
                {
                    public Func<string, bool>
                        Predicate
                    {
                        get;
                    }
                        = _ => true;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 50
        )
    ]
    public Task Fix_overwidth_initializer_moves_before_the_accessor_list_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    ↓Dictionary<string, int> PropertyName { get; } = new();↑
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    Dictionary<string, int> PropertyName { get; }
                        = new();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PropertyDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 26
        )
    ]
    public Task Fix_joinable_unary_break_in_expression_body_moves_arrow_like_single_line_input() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    ↓bool P => !
                        F(1 + 1, 2 + 2);↑
                }
                """,
                """
                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    bool P
                        => !F(
                            1 + 1,
                            2 + 2
                        );
                }
                """
            );
}
