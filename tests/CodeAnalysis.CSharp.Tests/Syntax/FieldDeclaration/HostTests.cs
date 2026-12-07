using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_field_sequence_preserves_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[System.Obsolete][System.NonSerialized]
            int field;↑

                int neighbor;
            }
            """,
            """
            class C
            {
                [System.Obsolete]
                [System.NonSerialized]
                int field;

                int neighbor;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_header_after_multiline_attribute_returns_to_field_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[
                    System.Obsolete
                ] public int Value;↑
            }
            """,
            """
            class C
            {
                [
                    System.Obsolete
                ]
                public int Value;
            }
            """
        );
}
