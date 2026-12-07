using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DeclarationPattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(DeclarationPatternSyntax),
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
    public Task Fix_whitespace_only_designation_break_joins_but_comment_keeps_designation_at_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(object o)
                {
                    bool a = o is ↓int
                          k↑;

                    bool b = o is ↓long

                        l↑;

                    bool c ↓= o is string // keep
                    s↑;

                    return a && b && c ? 1 : 0;
                }
            }
            """,
            """
            class C
            {
                int M(object o)
                {
                    bool a = o is int k;

                    bool b = o is long l;

                    bool c =
                        o is string // keep
                            s;

                    return a && b && c ? 1 : 0;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DeclarationPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_designation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(object o) => o is ↓int  	k↑ ? k : 0;
            }
            """,
            """
            class C
            {
                int M(object o) => o is int k ? k : 0;
            }
            """
        );
}
