using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeArgumentList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_chopped_lists() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete("x", true)]
                void A() { }

                [
                    System.Obsolete(
                        "x",
                        true
                    )
                ]
                void B() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_multiline_list_chops_one_entry_per_line_and_joins_comma_breaks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [
                    System.Obsolete↓("x",
                        true)↑
                ]
                void A() { }

                [
                    System.Obsolete↓(
                        "x"
                        , true
                    )↑
                ]
                void B() { }
            }
            """,
            """
            class C
            {
                [
                    System.Obsolete(
                        "x",
                        true
                    )
                ]
                void A() { }

                [
                    System.Obsolete(
                        "x",
                        true
                    )
                ]
                void B() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [System.Obsolete↓( "x" ,  true )↑]
                void M() { }
            }
            """,
            """
            class C
            {
                [System.Obsolete("x", true)]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeArgumentListSyntax),
            typeof(AttributeSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                [System.Obsolete↓("x",true)↑]
                void M() { }
            }
            """,
            """
            class C
            {
                [System.Obsolete("x", true)]
                void M() { }
            }
            """
        );
}
