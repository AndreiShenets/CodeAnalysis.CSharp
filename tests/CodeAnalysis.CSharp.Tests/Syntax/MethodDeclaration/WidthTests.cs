using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public partial class WidthTests
{
    [Test]
    [TestArea(
        typeof(QualifiedNameSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 25
    )]
    public Task Fix_whole_return_type_movement_preserves_delegated_name_and_type_argument_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System . Collections . Generic . List< int > M() => null;↑
                }
                """,
                """
                class C
                {
                    public static
                        System . Collections . Generic . List< int >
                        M() =>
                        null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 45,
        Items = ItemCount.Multiple
    )]
    public Task Fix_bodyless_parameter_chopping_satisfies_width_without_name_or_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(45)
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract void Method(int first, int second);↑
                }
                """,
                """
                abstract class C
                {
                    public abstract void Method(
                        int first,
                        int second
                    );
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task Fix_attribute_separation_satisfies_width_before_body_movement_or_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] void M(int value) { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    void M(int value) { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty
    )]
    public Task Fix_body_movement_satisfies_width_without_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public void M() { }↑
                }
                """,
                """
                class C
                {
                    public void M()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task Fix_parameter_chopping_stops_before_name_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void Method(int a, /* p */ int b) { }↑
                }
                """,
                """
                class C
                {
                    public static void Method(
                        int a, /* p */
                        int b
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 25,
        Items = ItemCount.Empty
    )]
    public Task Fix_name_movement_stops_before_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void M() { }↑
                }
                """,
                """
                class C
                {
                    public static void
                        M()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
    )]
    public Task Fix_parameter_chopping_then_name_and_return_type_movement_rebases_list_without_expanding_empty_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void MethodWithAVeryLongName(int first, int second) { }↑
                }
                """,
                """
                class C
                {
                    public static
                        void
                        MethodWithAVeryLongName(
                            int first,
                            int second
                        )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ExplicitInterfaceSpecifierSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_moves_initially_inline_explicit_interface_specifier_and_identifier_together() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓void System.IDisposable.Dispose() { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable.Dispose()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty
    )]
    public Task Fix_return_type_as_first_component_does_not_gain_a_blank_first_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓void MethodWithAVeryLongName() { }↑
                }
                """,
                """
                class C
                {
                    void
                        MethodWithAVeryLongName()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 16,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_compact_body_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                class C
                {
                    void M() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 15,
        Items = ItemCount.Empty
    )]
    public Task Fix_moves_compact_body_one_character_above_width_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(15)
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() { }↑
                }
                """,
                """
                class C
                {
                    void M()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 25,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_unavoidable_expression_width_on_a_separate_body_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    string M() =>
                        "An indivisible string longer than the configured limit";
                }
                """
            );
}
