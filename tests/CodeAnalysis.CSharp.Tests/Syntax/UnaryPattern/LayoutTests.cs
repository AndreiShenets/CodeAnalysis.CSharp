using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnaryPattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(UnaryPatternSyntax),
            typeof(IsPatternExpressionSyntax),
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
    public Task Fix_whitespace_only_pattern_break_joins_but_comment_keeps_pattern_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(object o)
                {
                    bool a = o is ↓not
                        null↑;

                    bool b = o is ↓not

                            string↑;

                    return ↓o is not // keep
                    int↑;
                }
            }
            """,
            """
            class C
            {
                bool M(object o)
                {
                    bool a = o is not null;

                    bool b = o is not string;

                    return o
                        is not // keep
                            int;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UnaryPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_not() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(object o) => o is ↓not 	 null↑;
            }
            """,
            """
            class C
            {
                bool M(object o) => o is not null;
            }
            """
        );
}
