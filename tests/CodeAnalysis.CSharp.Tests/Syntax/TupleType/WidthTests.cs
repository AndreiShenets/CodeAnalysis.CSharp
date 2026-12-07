using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleType;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_many_short_elements_and_exactly_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (long First, long Second, long Third, long Fourth) exactlyFifty;

                (int, int, int, int, int, int, int, int) manyElements;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Below,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓(long First, long Second, long Third, long Fourths)↑ values;
            }
            """,
            """
            class C
            {
                (
                    long First,
                    long Second,
                    long Third,
                    long Fourths
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_tuple_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    (int First, long Second)
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 27,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_tuple_line_one_above_width_limit_chops_after_declaration_steps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class C
                {
                    ↓(int First, long Second)↑
                        value;
                }
                """,
                """
                class C
                {
                    (
                        int First,
                        long Second
                    )
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 25,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_outer_chop_leaves_fitting_inner_tuple_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    ↓(int, (long A, long B))↑
                        value;
                }
                """,
                """
                class C
                {
                    (
                        int,
                        (long A, long B)
                    )
                        value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(DefaultExpressionSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_type_break_in_compact_threshold_places_elements_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    object M() ↓=> default((System.Collections.Generic.List<int
                        []>, System.DateTimeOffset))↑;
                }
                """,
                """
                class C
                {
                    object M() =>
                        default(
                            (
                                System.Collections.Generic.List<int[]>,
                                System.DateTimeOffset
                            )
                        );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_qualified_element_type_break_chops_tuple_and_moves_declarator_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓(int First, System.
                            Int32 Second) t = default↑;
                        _ = t;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        (
                            int First,
                            System.Int32
                                Second
                        )
                            t = default;

                        _ = t;
                    }
                }
                """
            );
}
