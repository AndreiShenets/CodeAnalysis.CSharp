using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 41,
        Items = ItemCount.Single
    )]
    public Task Fix_attribute_separation_satisfies_width_before_body_or_header_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_moves_whole_arrow_clause_one_above_limit_before_header_wrapping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_parameter_chopping_after_body_movement_stops_before_operator_component_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(OperatorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_whole_operator_component_movement_stops_before_return_type_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class ResultWithLongName { }

                class C
                {
                    ↓public static ResultWithLongName operator -(C value)
                        => null;↑
                }
                """,
                """
                class ResultWithLongName { }

                class C
                {
                    public static ResultWithLongName
                        operator -(C value)
                        => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IdentifierNameSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 30
    )]
    public Task Fix_whole_return_type_moves_after_operator_component_without_splitting_modifiers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class ResultWithLongName { }

                class C
                {
                    ↓public static ResultWithLongName operator -(C value)
                        => null;↑
                }
                """,
                """
                class ResultWithLongName { }

                class C
                {
                    public static
                        ResultWithLongName
                        operator -(C value)
                        => null;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ExplicitInterfaceSpecifierSyntax),
        typeof(OperatorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40
    )]
    public Task Fix_moves_inline_explicit_interface_specifier_with_operator_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
                    static ResultWithAVeryLongName
                        I<C>.operator -(C value)
                        => null;
                }
                """
            );
}
