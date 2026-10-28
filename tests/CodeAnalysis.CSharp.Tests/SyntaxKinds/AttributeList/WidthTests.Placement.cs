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
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_lambda_attribute_retains_field_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [
                        System.Obsolete
                    ]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.At,
        MaxLineLength = 42
    )]
    public Task Fix_lambda_attribute_stays_compact_at_field_line_limit_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                ↓class C
                {
                    System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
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
        WidthPosition.Below,
        MaxLineLength = 43
    )]
    public Task No_diagnostic_for_compact_lambda_attribute_below_field_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                class C
                {
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 42
    )]
    public Task Fix_lambda_attribute_measures_field_after_field_attribute_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                ↓class C
                {
                    [System.Obsolete] System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => 0;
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
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 48
    )]
    public Task Fix_lambda_attribute_includes_field_modifier_in_overlong_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                ↓class C
                {
                    static System.Func<int> f = [System.Obsolete]
                () => 0;
                }↑
                """,
                """
                class C
                {
                    static System.Func<int> f = [
                        System.Obsolete
                    ]
                    () => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ParameterSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 20
    )]
    public Task Fix_indexer_parameter_retains_current_prefix_after_exterior_correction() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓using System.Runtime.InteropServices;
                class C
                {
                    int this[[In, Out]
                int i] => i;
                }↑
                """,
                """
                using System.Runtime.InteropServices;

                class C
                {
                    int this[[
                        In,
                        Out
                    ]
                    int i] => i;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 50
    )]
    public Task Fix_method_leading_indentation_before_attribute_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                ↓class C
                {
                                        [System.Obsolete] void M() { }
                }↑
                """,
                """
                class C
                {
                    [System.Obsolete] void M() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(TypeParameterSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 34
    )]
    public Task Fix_containing_list_placement_precedes_attribute_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(34)
            .VerifyAsync(
                """
                ↓struct S<[A(nameof(System.String))] T> { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string s)
                    { }
                }↑
                """,
                """
                struct S<
                    [A(nameof(System.String))]
                    T
                > { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string s)
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 50
    )]
    public Task No_diagnostic_for_neighbor_width_outside_attributed_declaration() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] void M() { } int extraordinarilyLongFieldName;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(TypeParameterSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_type_parameter_exterior_shortens_nameof_before_descendant_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓struct S<[A(nameof(System.String))] T> { }
                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }↑
                """,
                """
                struct S<
                    [A(nameof(System.String))]
                    T
                > { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value) { }
                }
                """
            );
}
