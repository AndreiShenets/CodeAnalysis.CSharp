using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeArgument;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_name_colon_value_uses_argument_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [
                    System.Obsolete(
                        ↓message:
                                "x"↑,
                        ↓error:

                        true↑
                    )
                ]
                void M() { }
            }
            """,
            """
            class C
            {
                [
                    System.Obsolete(
                        message:
                            "x",
                        error:
                            true
                    )
                ]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_name_equals_value_after_trailing_equals_uses_baseline_plus_one_and_lone_equals_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [
                    System.Obsolete(
                        "x",
                        ↓DiagnosticId =
                                "A"↑,
                        ↓UrlFormat
                            =
                        "u"↑
                    )
                ]
                void M() { }
            }
            """,
            """
            class C
            {
                [
                    System.Obsolete(
                        "x",
                        DiagnosticId =
                            "A",
                        UrlFormat =
                            "u"
                    )
                ]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_name_colon_and_around_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [System.Obsolete(↓message:"x"↑, ↓DiagnosticId="A"↑)]
                void M() { }
            }
            """,
            """
            class C
            {
                [System.Obsolete(message: "x", DiagnosticId = "A")]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_after_name_colon_and_around_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [System.Obsolete(↓message: 	"x"↑, ↓DiagnosticId  =   "A"↑)]
                void M() { }
            }
            """,
            """
            class C
            {
                [System.Obsolete(message: "x", DiagnosticId = "A")]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentSyntax),
            typeof(AttributeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_unary_break_keeps_named_argument_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class MyAttrAttribute : System.Attribute
                {
                    public int Flag { get; set; }
                }

                [MyAttr(Flag = ↓-
                    1↑)]
                class C { }
                """,
                """
                class MyAttrAttribute : System.Attribute
                {
                    public int Flag { get; set; }
                }

                [MyAttr(Flag = -1)]
                class C { }
                """
            );
}
