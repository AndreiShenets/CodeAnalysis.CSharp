using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 50
    )]
    public Task Fix_exterior_width_precedes_compact_method_body_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public void ExecuteWithDetailedName() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public void ExecuteWithDetailedName() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        MaxLineLength = 31
    )]
    public Task No_diagnostic_at_limit_minus_one() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(31)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_at_exact_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [System.Obsolete] struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 29
    )]
    public Task Fix_exterior_at_limit_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                ↓[System.Obsolete] struct S { }↑
                """,
                """
                [System.Obsolete]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_exterior_width_splits_whole_sequence_without_expanding_short_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] struct S { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Multiple
    )]
    public Task Fix_rightmost_list_expansion_leaves_earlier_short_list_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓[System.CLSCompliant(false)][System.Obsolete, System.Serializable] struct S { }↑
                """,
                """
                [System.CLSCompliant(false)]
                [
                    System.Obsolete,
                    System.Serializable
                ]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 32,
        Items = ItemCount.Multiple
    )]
    public Task Fix_remaining_overlong_earlier_list_expands_after_rightmost_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓[System.CLSCompliant(false), System.Serializable][System.Obsolete, System.Diagnostics.DebuggerDisplay("S")]
                struct S { }↑
                """,
                """
                [
                    System.CLSCompliant(false),
                    System.Serializable
                ]
                [
                    System.Obsolete,
                    System.Diagnostics.DebuggerDisplay("S")
                ]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(StructDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 30,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_exhausted_opaque_argument_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                [
                    System.Obsolete("This delegated attribute argument remains unavoidably long.")
                ]
                struct S { }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_exterior_before_method_arrow_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] int M() => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    int M() => 0;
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
        MaxLineLength = 30
    )]
    public Task Fix_exterior_before_constructor_block_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] public C() { }
                }↑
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
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45
    )]
    public Task Fix_exterior_before_constructor_arrow_width_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] C() => System.GC.KeepAlive(0);
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C() => System.GC.KeepAlive(0);
                }
                """
            );
}
