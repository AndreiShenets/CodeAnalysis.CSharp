using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VarPattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(VarPatternSyntax),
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
                bool M(object o, (int, int) t)
                {
                    bool a = o is ↓var
                        x↑;

                    bool b = t is ↓var

                        (y, z)↑;

                    return ↓o is var // keep
                    w↑;
                }
            }
            """,
            """
            class C
            {
                bool M(object o, (int, int) t)
                {
                    bool a = o is var x;

                    bool b = t is var (y, z);

                    return o
                        is var // keep
                            w;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VarPatternSyntax),
            typeof(IsPatternExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_var() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(object o) => o is ↓var 	 x↑;
            }
            """,
            """
            class C
            {
                bool M(object o) => o is var x;
            }
            """
        );
}
