using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedVariableDesignation;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(DeclarationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_nested_discard_and_canonical_multiline_designations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M((int, (int, string)) pair)
                {
                    var (id, value) = pair;
                    var (key, (code, name)) = pair;
                    var (first, _) = pair;

                    var (
                        second,
                        (
                            third,
                            _
                        )
                    )
                        = pair;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(DeclarationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_designation_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, int, int) values)
                {
                    var ↓(first

                        , second, _

                    )↑
                        = values;
                }
            }
            """,
            """
            class C
            {
                void M((int, int, int) values)
                {
                    var (
                        first,
                        second,
                        _
                    )
                        = values;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(ParenthesizedVariableDesignationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_nested_designation_chops_itself_inside_chopped_outer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(((int, int), int) pair)
                {
                    var ↓((id,
                        code), _)↑
                        = pair;
                }
            }
            """,
            """
            class C
            {
                void M(((int, int), int) pair)
                {
                    var (
                        (
                            id,
                            code
                        ),
                        _
                    )
                        = pair;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(ParenthesizedVariableDesignationSyntax),
            AssertionKind.Fix,
            Trigger.CompactExpansionThreshold,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_long_nested_designation_expands_itself_and_outer_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, (int, int, int)) values)
                {
                    var ↓(id, (firstValue, secondValue, thirdValueWithLongerName))↑
                        = values;
                }
            }
            """,
            """
            class C
            {
                void M((int, (int, int, int)) values)
                {
                    var (
                        id,
                        (
                            firstValue,
                            secondValue,
                            thirdValueWithLongerName
                        )
                    )
                        = values;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(DeclarationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var ↓(first,_)↑ = (1, 2);
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var (first, _) = (1, 2);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParenthesizedVariableDesignationSyntax),
            typeof(DeclarationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    var ↓( first ,  _	)↑ = (1, 2);
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    var (first, _) = (1, 2);
                }
            }
            """
        );
}
