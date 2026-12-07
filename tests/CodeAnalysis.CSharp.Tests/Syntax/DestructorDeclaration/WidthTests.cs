using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DestructorDeclaration;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 12
        )
    ]
    public Task No_diagnostic_for_compact_body_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(12)
            .VerifyAsync(
                """
                class C
                {
                    ~C() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 11
        )
    ]
    public Task Fix_moves_compact_body_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(11)
            .VerifyAsync(
                """
                class C
                {
                    ↓~C() { }↑
                }
                """,
                """
                class C
                {
                    ~C()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 22
        )
    ]
    public Task Fix_moves_whole_arrow_clause_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    ↓unsafe ~C() => _ = 0;↑
                }
                """,
                """
                class C
                {
                    unsafe ~C()
                        => _ = 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 20,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_body_then_name_movement_keeps_tilde_name_and_empty_list_attached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(20)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class LongName
                {
                    ↓unsafe ~LongName() { }↑
                }
                """,
                """
                class LongName
                {
                    unsafe
                        ~LongName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 22
        )
    ]
    public Task Fix_bodyless_name_moves_below_modifier_without_moving_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(22)
            .VerifyAsync(
                """
                class LongName
                {
                    ↓extern ~LongName();↑
                }
                """,
                """
                class LongName
                {
                    extern
                        ~LongName();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 16
        )
    ]
    public Task No_diagnostic_for_unavoidable_name_width_without_modifiers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class
                    LongDestructorName
                {
                    ~LongDestructorName()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 25
        )
    ]
    public Task Fix_exterior_attribute_width_keeps_compact_body_inline_after_remeasurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] ~C() { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    ~C() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 14,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_second_modifier_moves_after_name_keeping_first_modifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C
                {
                    ↓unsafe extern ~C();↑
                }
                """,
                """
                class C
                {
                    unsafe
                        extern
                        ~C();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 30,
            ExplicitUniqueAttribute = "Tilde-name join precedes width"
        )
    ]
    public Task Fix_overlong_line_after_tilde_name_join_moves_name_below_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                unsafe class VeryLongClassName
                {
                    ↓extern ~
                        VeryLongClassName();↑
                }
                """,
                """
                unsafe class VeryLongClassName
                {
                    extern
                        ~VeryLongClassName();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 26,
            ExplicitUniqueAttribute = "Width applies after the empty-interior join"
        )
    ]
    public Task Fix_overlong_line_after_empty_parameter_join_moves_name_below_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                unsafe class LongClassName
                {
                    ↓extern ~LongClassName(
                    );↑
                }
                """,
                """
                unsafe class LongClassName
                {
                    extern
                        ~LongClassName();
                }
                """
            );
}
