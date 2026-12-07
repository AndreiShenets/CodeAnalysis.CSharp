using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Parameter;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_parts_flat_separated_parts_and_separated_multiline_types() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M(
                    [In] ref int first,
                    ref
                        int second,
                    [Out]
                    out
                        int third,
                    ref
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        map,
                    System.Collections.Generic.List<
                        int
                    >
                        list,
                    [In][Out] int fourth = 4,
                    int
                        fifth
                        = 5
                )
                {
                    third = 0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_parts_use_flat_parameter_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            static class C
            {
                static void M(
                    ↓this

                ref
                        int

            value↑,
                    ↓scoped ref
              int

                    other↑,
                    ↓in int third

              = 3↑
                )
                { }
            }
            """,
            """
            static class C
            {
                static void M(
                    this
                        ref
                        int
                        value,
                    scoped ref
                        int
                        other,
                    in int third
                        = 3
                )
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_type_separates_modifier_and_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(
                    ↓ref System.Collections.Generic.Dictionary<
                            string,
                            int
                        > value↑,
                    ↓System.Collections.Generic.List<
                        int
                    > other↑
                )
                { }
            }
            """,
            """
            class C
            {
                void M(
                    ref
                        System.Collections.Generic.Dictionary<
                            string,
                            int
                        >
                        value,
                    System.Collections.Generic.List<
                        int
                    >
                        other
                )
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_part_boundary_comments_stay_with_their_tokens_at_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(
                    ↓ref // modifier
                int value↑,
                    ↓int /* type */
                // name
              other↑
                )
                { }
            }
            """,
            """
            class C
            {
                void M(
                    ref // modifier
                        int value,
                    int /* type */
                        // name
                        other
                )
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_attribute_sequence_splits_for_physical_sequence_or_multiline_remainder() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M(
                    ↓[In]

                    [Out] ref int first↑,
                    ↓[In] ref
                int second↑,
                    ↓[In] string third =
                        @"first
              last"↑
                )
                { }
            }
            """,
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M(
                    [In]
                    [Out]
                    ref int first,
                    [In]
                    ref
                        int second,
                    [In]
                    string third =
                        @"first
              last"
                )
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_lone_default_equals_joins_name_and_value_moves_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(
                    ↓int first
                        =

                1↑,
                    int second = 2
                )
                {
                }
            }
            """,
            """
            class C
            {
                void M(
                    int first =
                        1,
                    int second = 2
                )
                {
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(ParameterListSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_attributes_modifiers_name_and_default() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M(↓[In][Out]ref@C@x↑, ↓int@y= 0↑) { }
            }
            """,
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M([In][Out] ref @C @x, int @y = 0) { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterSyntax),
            typeof(ParameterListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_attributes_modifiers_name_and_default() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M(↓[In] [Out]	ref  @C  @x↑, ↓int  @y  = 0↑) { }
            }
            """,
            """
            using System.Runtime.InteropServices;

            class C
            {
                void M([In][Out] ref @C @x, int @y = 0) { }
            }
            """
        );
}
