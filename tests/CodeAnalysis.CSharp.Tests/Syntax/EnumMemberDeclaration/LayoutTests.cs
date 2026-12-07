using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EnumMemberDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(EnumMemberDeclarationSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_compact_members_with_optional_attributes_and_values() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E { [System.Obsolete] A = 1, B }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EnumMemberDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_sequence_places_name_at_member_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                enum E
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)]
                A = 1↑,
                    B = 2
                }
                """,
                """
                enum E
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    A = 1,
                    B = 2
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EnumMemberDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_value_clause_separates_attribute_without_editing_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                enum E
                {
                    ↓[System.Obsolete] A =
                        1
                        + 2↑,
                    [System.Obsolete] B = 4
                }
                """,
                """
                enum E
                {
                    [System.Obsolete]
                    A =
                        1
                        + 2,
                    [System.Obsolete] B = 4
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(EnumMemberDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_attribute_places_name_below_list_without_shifting_its_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                enum E
                {
                    ↓[
                        System.Obsolete
                    ] A = 1↑
                }
                """,
                """
                enum E
                {
                    [
                        System.Obsolete
                    ]
                    A = 1
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(EnumMemberDeclarationSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_lone_value_equals_joins_name_and_value_moves_to_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            enum E
            {
                ↓Value
                    =

              1↑,
            }
            """,
            """
            enum E
            {
                Value =
                    1,
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumMemberDeclarationSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_attributes_and_value_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            enum E { ↓[A]A= 1↑ }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            enum E { [A] A = 1 }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EnumMemberDeclarationSyntax),
            typeof(EnumDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_attributes_and_value_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            enum E { ↓[A] 	[B(false)]  A  = 1↑ }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            enum E { [A][B(false)] A = 1 }
            """
        );
}
