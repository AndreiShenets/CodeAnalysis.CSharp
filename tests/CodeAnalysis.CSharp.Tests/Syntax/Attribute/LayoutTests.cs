using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Attribute;

public class LayoutTests
{
    [Test]
    [TestArea(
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
    )]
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
    [TestArea(
        typeof(AttributeSyntax),
        typeof(AttributeListSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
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
}
