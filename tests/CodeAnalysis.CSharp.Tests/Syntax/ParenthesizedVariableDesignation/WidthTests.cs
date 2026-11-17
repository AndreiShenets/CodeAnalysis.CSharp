using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedVariableDesignation;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedVariableDesignationSyntax),
        typeof(DeclarationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_three_entries_and_exactly_fifty_characters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M((int, int, int) values)
                {
                    var (firstValue, secondValue, thirdValueWithLongNames) = values;
                    var (a, b, _) = values;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedVariableDesignationSyntax),
        typeof(DeclarationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.EntryCount,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_four_short_entries_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, int, int, int) values)
                {
                    var ↓(a, b, c, _)↑
                        = values;
                }
            }
            """,
            """
            class C
            {
                void M((int, int, int, int) values)
                {
                    var (
                        a,
                        b,
                        c,
                        _
                    )
                        = values;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedVariableDesignationSyntax),
        typeof(DeclarationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_three_entries_at_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M((int, int, int) values)
                {
                    var ↓(firstValue, secondValue, thirdValueWithLongerName)↑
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
                        firstValue,
                        secondValue,
                        thirdValueWithLongerName
                    )
                        = values;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedVariableDesignationSyntax),
        typeof(DeclarationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 26,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overlong_compact_designation_expands_in_one_step() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    void M((int, int) p)
                    {
                        var ↓(first, second)↑
                            = p;
                    }
                }
                """,
                """
                class C
                {
                    void M((int, int) p)
                    {
                        var (
                            first,
                            second
                        )
                            = p;
                    }
                }
                """
            );
}
