using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterpolationAlignmentClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(InterpolationAlignmentClauseSyntax),
        typeof(InterpolationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_whitespace_only_value_break_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int n) => $"{n↓,
                        5↑}|{n↓,
                    -3↑:X}";
            }
            """,
            """
            class C
            {
                string M(int n) => $"{n,5}|{n,-3:X}";
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationAlignmentClauseSyntax),
        typeof(InterpolationSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_after_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int n) => $"{n↓,  5↑}|{n↓, 	-3↑:X}";
            }
            """,
            """
            class C
            {
                string M(int n) => $"{n,5}|{n,-3:X}";
            }
            """
        );
}
