using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExpressionColon;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ExpressionColonSyntax),
            typeof(SubpatternSyntax),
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
                string Inner = "";

                bool M(C c)
                {
                    bool a = c is { ↓Inner.Length
                        :↑ 0 };

                    return c is { ↓Inner.Length

                            :↑ 1 };
                }
            }
            """,
            """
            class C
            {
                string Inner = "";

                bool M(C c)
                {
                    bool a = c is { Inner.Length: 0 };

                    return c is { Inner.Length: 1 };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExpressionColonSyntax),
            typeof(SubpatternSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_colon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string Inner = "";

                bool M(C c) => c is { ↓Inner.Length 	:↑ 0 };
            }
            """,
            """
            class C
            {
                string Inner = "";

                bool M(C c) => c is { Inner.Length: 0 };
            }
            """
        );
}
