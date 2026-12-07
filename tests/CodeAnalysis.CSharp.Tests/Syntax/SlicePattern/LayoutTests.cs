using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SlicePattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SlicePatternSyntax),
            typeof(ListPatternSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_pattern_break_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[] items)
                {
                    bool a = items is [1, ↓..
                        var rest↑];

                    bool b = items is [↓..

                            [2]↑, 3];

                    return a && b;
                }
            }
            """,
            """
            class C
            {
                bool M(int[] items)
                {
                    bool a = items is [1, .. var rest];

                    bool b = items is [.. [2], 3];

                    return a && b;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SlicePatternSyntax),
            typeof(ListPatternSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_slice_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[] items) => items is [1, ↓..var rest↑];
            }
            """,
            """
            class C
            {
                bool M(int[] items) => items is [1, .. var rest];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SlicePatternSyntax),
            typeof(ListPatternSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_slice_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int[] items) => items is [1, ↓.. 	 var rest↑];
            }
            """,
            """
            class C
            {
                bool M(int[] items) => items is [1, .. var rest];
            }
            """
        );
}
