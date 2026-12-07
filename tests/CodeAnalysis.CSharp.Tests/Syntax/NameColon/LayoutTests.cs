using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NameColon;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(NameColonSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_colon_break_joins_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int A, int B) M(int value, string text)
                {
                    M(↓value
                        :↑ 1, text: "");

                    bool b = text is { ↓Length

                            :↑ 0 };

                    return (↓A
                    :↑ 1, B: 2);
                }
            }
            """,
            """
            class C
            {
                (int A, int B) M(int value, string text)
                {
                    M(value: 1, text: "");

                    bool b = text is { Length: 0 };

                    return (A: 1, B: 2);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameColonSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_keeps_colon_at_name_baseline_plus_one_and_the_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value, string text)
                {
                    M↓(value // keep
                    : 1, text: "")↑;
                }
            }
            """,
            """
            class C
            {
                void M(int value, string text)
                {
                    M(
                        value // keep
                            : 1,
                        text: ""
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NameColonSyntax),
            typeof(ArgumentSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (int A, int B) M(int value) => (↓A 	:↑ value, ↓B  :↑ 2);
            }
            """,
            """
            class C
            {
                (int A, int B) M(int value) => (A: value, B: 2);
            }
            """
        );
}
