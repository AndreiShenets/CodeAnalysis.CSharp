using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            MaxLineLength = 24,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_body_one_below_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    public C(int x) { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 23,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_compact_body_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(23)
            .VerifyAsync(
                """
                class C
                {
                    public C(int x) { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 22,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_one_above_limit_stops_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    ↓public C(int x) { }↑
                }
                """,
                """
                class C
                {
                    public C(int x)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 35,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_body_width_satisfied_before_initializer_or_parameter_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    ↓C(int value) : base() { /* body */ }↑
                }
                """,
                """
                class C
                {
                    C(int value) : base()
                    { /* body */ }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 42,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whole_arrow_clause_width_includes_semicolon_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class C
                {
                    ↓public C() => System.GC.KeepAlive(0);↑ // end
                }
                """,
                """
                class C
                {
                    public C()
                        => System.GC.KeepAlive(0); // end
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 30
        )
    ]
    public Task Fix_whole_arrow_clause_moves_before_initializer_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓C(int value) : base() => _ = value;↑
                }
                """,
                """
                class C
                {
                    C(int value) : base()
                        => _ = value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 24,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_initializer_separation_stops_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    ↓public C(int x) : base() { }↑
                }
                """,
                """
                class C
                {
                    public C(int x)
                        : base()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 12,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_static_constructor_width_skips_initializer_and_empty_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class C
                {
                    ↓static C() { }↑
                }
                """,
                """
                class C
                {
                    static
                        C()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_name_width_skips_empty_list_in_bodyless_constructor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    ↓public extern LongConstructorName();↑
                }
                """,
                """
                class LongConstructorName
                {
                    public extern
                        LongConstructorName();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_unavoidable_name_width_without_modifiers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class
                    LongConstructorName
                {
                    LongConstructorName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 44,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_exterior_attribute_width_before_bodyless_header_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public extern C(int first, int second);↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public extern C(int first, int second);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_exterior_attribute_width_keeps_short_compact_body_inline_after_remeasurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public C() { }↑

                    ↓[System.Obsolete] C(int x) => _ = x;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public C() { }

                    [System.Obsolete]
                    C(int x) => _ = x;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 16,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_modifiers_after_the_first_move_right_to_left_after_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal extern C();↑
                }
                """,
                """
                class C
                {
                    protected
                        internal
                        extern
                        C();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 22,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_modifier_movement_stops_when_remaining_modifier_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class C
                {
                    ↓protected internal extern C();↑
                }
                """,
                """
                class C
                {
                    protected internal
                        extern
                        C();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameter_chop_stops_width_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class Cc
                {
                    public extern Cc↓(int first, int second)↑;
                }
                """,
                """
                class Cc
                {
                    public extern Cc(
                        int first,
                        int second
                    );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Width applies after the empty-interior join"
        )
    ]
    public Task Fix_overlong_line_after_empty_parameter_join_moves_name_below_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    ↓public extern LongConstructorName(
                    );↑
                }
                """,
                """
                class LongConstructorName
                {
                    public extern
                        LongConstructorName();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_parameter_opener_join_causes_overlength_and_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public extern C
                    (int firstValue, int secondValue);↑
                }
                """,
                """
                class C
                {
                    public extern C(
                        int firstValue,
                        int secondValue
                    );
                }
                """
            );
}
