using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RelationalPattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RelationalPatternSyntax),
            typeof(BinaryPatternSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_value_break_joins_but_comment_keeps_value_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int n)
                {
                    bool a = n is ↓>
                            5↑ and ↓<

                        10↑;

                    return ↓n is >= // keep
                    0↑;
                }
            }
            """,
            """
            class C
            {
                bool M(int n)
                {
                    bool a = n is > 5 and < 10;

                    return n
                        is >= // keep
                            0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RelationalPatternSyntax),
            typeof(BinaryPatternSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int n) => n is ↓>5↑ and ↓<=9↑;
            }
            """,
            """
            class C
            {
                bool M(int n) => n is > 5 and <= 9;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RelationalPatternSyntax),
            typeof(BinaryPatternSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_after_operator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int n) => n is ↓> 	 5↑ and ↓<   9↑;
            }
            """,
            """
            class C
            {
                bool M(int n) => n is > 5 and < 9;
            }
            """
        );
}
