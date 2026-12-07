using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ThrowExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ThrowExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_values() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                object M(object o, object p)
                {
                    object a = o ?? throw new System.Exception();

                    return
                        p
                        ?? throw
                            new System.Exception();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowExpressionSyntax),
            typeof(BinaryExpressionSyntax),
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
    public Task Fix_separated_value_keeps_its_line_at_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object M(object o, object p)
                {
                    object a =
                        o
                        ?? ↓throw

                                    new System.Exception()↑;

                    return
                        p
                        ?? ↓throw // value
                        new System.Exception()↑;
                }
            }
            """,
            """
            class C
            {
                object M(object o, object p)
                {
                    object a =
                        o
                        ?? throw
                            new System.Exception();

                    return
                        p
                        ?? throw // value
                            new System.Exception();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_after_throw() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object M(object o) => o ?? ↓throw  	new System.Exception()↑;
            }
            """,
            """
            class C
            {
                object M(object o) => o ?? throw new System.Exception();
            }
            """
        );
}
