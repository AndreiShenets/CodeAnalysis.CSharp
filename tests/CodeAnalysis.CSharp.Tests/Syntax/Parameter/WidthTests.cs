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
                        ref System.Collections.Generic.List<int> valueNa,
                        [System.Runtime.InteropServices.In] ref int value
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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
        MaxLineLength = 17,
        Items = ItemCount.Single
    )]
    public Task Fix_modifiers_move_right_to_left_while_first_part_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(17)
            .VerifyAsync(
                """
                class C
                {
                    void M(
                        ↓scoped ref System.Int32 values↑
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
                            System.Int32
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
    public Task Fix_default_split_precedes_name_move_and_narrow_modifier_keeps_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                static class C
                {
                    static void M(
                        ↓this System.Collections.ArrayList values↑,
                        in System.Int32 valueName ↓= 12345↑,
                        ↓in System.Collections.ArrayList listName = null↑
                    )
                    { }
                }
                """,
                """
                static class C
                {
                    static void M(
                        this System.Collections.ArrayList
                            values,
                        in System.Int32 valueName =
                            12345,
                        in System.Collections.ArrayList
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
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    int this↓[System.Collections.Specialized.StringCollection index]↑
                        => 0;
                }
                """,
                """
                class C
                {
                    int this[
                        System.Collections.Specialized.StringCollection
                            index
                    ]
                        => 0;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple
    )]
    public Task Fix_record_primary_constructor_splits_over_50_attribute_and_adds_blank_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                using System;

                public sealed record McpLatestSignInResponse↓(
                    DateTimeOffset StartedAt,
                    int Status,
                    [property: Obsolete("Long enough to exceed 50 columns")] string? Failure
                )↑;
                """,
                """
                using System;

                public sealed record McpLatestSignInResponse(
                    DateTimeOffset StartedAt,
                    int Status,

                    [property: Obsolete("Long enough to exceed 50 columns")]
                    string? Failure
                );
                """
            );

    [Test]
    [TestArea(
        typeof(ParameterSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_attributed_parameter_within_50_columns() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            public sealed record R(
                DateTimeOffset StartedAt,
                [property: Obsolete] string? Failure
            );
            """
        );
}
