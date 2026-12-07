using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NameEquals;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(AttributeArgumentSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task
        Fix_attribute_named_prefixes_join_lone_equals_or_normalize_leading_equals_without_moving_expressions() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
                """
                [
                    System.Obsolete(
                        ↓DiagnosticId
                            =↑
                            "ID",
                        ↓UrlFormat

                                    =↑ "https://example.test/{0}"
                    )
                ]
                class C
                {
                }
                """,
                """
                [
                    System.Obsolete(
                        DiagnosticId =
                            "ID",
                        UrlFormat
                            = "https://example.test/{0}"
                    )
                ]
                class C
                {
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(NameEqualsSyntax),
            typeof(AnonymousObjectMemberDeclaratorSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_anonymous_member_prefixes_without_formatting_their_expression_siblings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object item =
                    new
                    {
                        ↓Name
                            =↑
                            1,
                        ↓Other

                                    =↑ 2
                    };
            }
            """,
            """
            class C
            {
                object item =
                    new
                    {
                        Name =
                            1,
                        Other
                            = 2
                    };
            }
            """
        );
}
