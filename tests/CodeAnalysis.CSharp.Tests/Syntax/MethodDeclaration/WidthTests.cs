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
                    ↓public static System . Collections . Generic . List< int > M() =>
                        null;↑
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
        typeof(MethodDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Single
    )]
    public Task Fix_name_width_move_rebases_clause_start_but_not_arrow_or_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Int32 LongMethodName<T>() where T : class
                        => 0
                        ;↑
                }
                """,
                """
                class C
                {
                    public static System.Int32
                        LongMethodName<T>()
                            where T : class
                        => 0
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PredefinedTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty
    )]
    public Task Fix_void_width_fallback_moves_return_type_with_name_without_splitting_them() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                class C
                {
                    ↓public static void MethodWithAVeryLongName() { }↑
                }
                """,
                """
                class C
                {
                    public static
                        void MethodWithAVeryLongName()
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
        MaxLineLength = 30
    )]
    public Task Fix_void_explicit_interface_header_remains_intact_when_only_body_can_move() =>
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
                    void System.IDisposable.Dispose()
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
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30,
        Items = ItemCount.Empty
    )]
    public Task Fix_long_return_type_moves_explicit_interface_component_without_a_blank_first_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C : System.ICloneable
                {
                    ↓System.Object System.ICloneable.Clone()
                        => null;↑
                }
                """,
                """
                class C : System.ICloneable
                {
                    System.Object
                        System.ICloneable.Clone()
                        => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_return_types_at_or_below_indent_size_despite_unavoidable_header_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                interface I
                {
                    int FirstMethodWithAnUnavoidableLongName();
                    long SecondMethodWithAnUnavoidableLongName();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty,
        IndentSize = 2
    )]
    public Task Fix_return_type_one_character_longer_than_configured_indent_size_can_move_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(20)
            .WithIndentSize(2)
            .VerifyAsync(
                """
                interface I
                {
                  ↓int MethodWithAVeryLongName();↑
                }
                """,
                """
                interface I
                {
                  int
                    MethodWithAVeryLongName();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MethodDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Empty,
        IndentSize = 2
    )]
    public Task No_diagnostic_for_void_name_break_even_when_void_is_longer_than_configured_indent_size() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .WithIndentSize(2)
            .VerifyAsync(
                """
                interface I
                {
                  void MethodWithAVeryLongName();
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
