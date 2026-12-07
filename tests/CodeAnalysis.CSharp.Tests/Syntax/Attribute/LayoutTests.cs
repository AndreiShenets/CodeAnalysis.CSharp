using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Attribute;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeSyntax),
            typeof(AttributeListSyntax),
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
    public Task Fix_whitespace_only_opener_break_joins_but_comment_keeps_opener_one_level_beyond_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [
                    ↓System.Obsolete
                        ("x")↑
                ]
                void A() { }

                [
                    ↓System.Obsolete

                ("x")↑
                ]
                void B() { }

                [
                    ↓System.Obsolete // keep
                    ("x")↑
                ]
                void D() { }
            }
            """,
            """
            class C
            {
                [
                    System.Obsolete("x")
                ]
                void A() { }

                [
                    System.Obsolete("x")
                ]
                void B() { }

                [
                    System.Obsolete // keep
                        ("x")
                ]
                void D() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeSyntax),
            typeof(AttributeListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [↓System.Obsolete 	("x")↑]
                void M() { }
            }
            """,
            """
            class C
            {
                [System.Obsolete("x")]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeSyntax),
            typeof(AttributeListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_break_before_argument_list_keeps_attribute_list_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                [↓System.Obsolete
                    ("x")↑]
                class C
                {
                }
                """,
                """
                [System.Obsolete("x")]
                class C
                {
                }
                """
            );
}
