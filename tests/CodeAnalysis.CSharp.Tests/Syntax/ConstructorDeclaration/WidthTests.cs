using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 24,
        Items = ItemCount.Empty
    )]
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
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 23,
        Items = ItemCount.Empty
    )]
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
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 22,
        Items = ItemCount.Empty
    )]
    public Task Fix_body_one_above_limit_stops_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 35,
        Trivia = TriviaKind.BlockComment
    )]
    public Task Fix_body_width_satisfied_before_initializer_or_parameter_changes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 24,
        Items = ItemCount.Empty
    )]
    public Task Fix_initializer_separation_stops_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 12,
        Items = ItemCount.Empty
    )]
    public Task Fix_static_constructor_width_skips_initializer_and_empty_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Empty
    )]
    public Task Fix_name_width_skips_empty_list_in_bodyless_constructor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 16,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_unavoidable_name_width_without_modifiers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    LongConstructorName()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 25,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_when_neighboring_member_exceeds_width_but_constructor_fits() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    C(int value) { } int extraordinarilyLongField;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 44,
        Items = ItemCount.Single
    )]
    public Task Fix_exterior_attribute_width_before_bodyless_header_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task Fix_exterior_attribute_width_keeps_short_compact_body_inline_after_remeasurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public C() { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public C() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 24,
        Items = ItemCount.Multiple
    )]
    public Task Fix_parameter_width_then_name_movement_rebases_list_and_keeps_initializer_flat() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class LongConstructorName
                {
                    ↓public LongConstructorName(int first, int second) : base() { }↑
                }
                """,
                """
                class LongConstructorName
                {
                    public
                        LongConstructorName(
                            int first,
                            int second
                        )
                        : base()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_parameter_width_includes_bodyless_semicolon_comment_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    ↓public extern C(int value);↑ // This attached comment remains overlong.
                }
                """,
                """
                class C
                {
                    public extern C(
                        int value
                    ); // This attached comment remains overlong.
                }
                """
            );
}
