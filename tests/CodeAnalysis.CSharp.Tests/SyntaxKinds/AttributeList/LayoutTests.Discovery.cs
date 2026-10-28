using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.AttributeList;

public partial class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Diagnostic_for_attributed_enum_requiring_list_and_exterior_formatting() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[System.Obsolete,
            System.CLSCompliant(false)] enum E { Value }↑
            """
        );

    [Test]
    [TestArea(
        typeof(EnumDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_unattributed_enum_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E {
            First, Second
                  }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Diagnostic_for_multiline_assembly_attribute_argument() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[assembly: System.CLSCompliant(
                true)]↑
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(EnumDeclarationSyntax),
        AssertionKind.Diagnostic,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Diagnostic_for_multiple_top_level_attributed_enums() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[System.Obsolete,
            System.CLSCompliant(false)] enum First { Value }
            [System.Obsolete,
            System.CLSCompliant(false)] enum Second { Value }↑
            """
        );
}
