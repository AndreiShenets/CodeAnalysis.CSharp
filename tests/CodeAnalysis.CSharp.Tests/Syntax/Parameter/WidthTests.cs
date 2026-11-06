using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 57,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_entry_lines_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(57)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In] ref int value,
                        ref System.Collections.Generic.List<int> valueNam
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 56,
        Items = ItemCount.Single
    )]
    public Task Fix_entry_line_one_above_width_splits_attributes_before_header_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(56)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        ↓[System.Runtime.InteropServices.In] ref int value↑
                    )
                    { }
                }
                """,
                """
                class C
                {
                    void M(
                        [System.Runtime.InteropServices.In]
                        ref int value
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_type_stays_after_modifier_not_wider_than_one_indent() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                static class C
                {
                    static void M(
                        ↓this System.Collections.Generic.List<int> values↑,
                        ↓ref System.Collections.Generic.List<int> valueName↑
                    )
                    { }
                }
                """,
                """
                static class C
                {
                    static void M(
                        this System.Collections.Generic.List<int>
                            values,
                        ref System.Collections.Generic.List<int>
                            valueName
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 17,
        Items = ItemCount.Single
    )]
    public Task Fix_modifiers_move_right_to_left_while_first_part_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        ↓scoped ref System.ReadOnlySpan<int> values↑
                    )
                    { }
                }
                """,
                """
                class C
                {
                    void M(
                        scoped
                            ref
                            System.ReadOnlySpan<int>
                            values
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_default_value_split_precedes_header_part_movement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        in System.Int32 valueName ↓= 12345↑,
                        ↓in System.Collections.Generic.List<int> listName = null↑
                    )
                    { }
                }
                """,
                """
                class C
                {
                    void M(
                        in System.Int32 valueName =
                            12345,
                        in System.Collections.Generic.List<int>
                            listName = null
                    )
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_bracketed_list_chops_before_parameter_header_parts_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int this↓[System.Collections.Generic.List<int> index]↑
                        => 0;
                }
                """,
                """
                class C
                {
                    int this[
                        System.Collections.Generic.List<int>
                            index
                    ]
                        => 0;
                }
                """
            );
}
