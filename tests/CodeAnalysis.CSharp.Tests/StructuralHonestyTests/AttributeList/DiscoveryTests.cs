using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

public class DiscoveryTests
{
    [Test]
    public Task Diagnostic_on_compilation_unit_absorbs_attributed_enum_changes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[System.Obsolete,
            System.CLSCompliant(false)] enum E { Value }↑
            """
        );

    [Test]
    public Task No_diagnostic_for_unattributed_enum_layout() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
              enum E {
            First, Second
                  }
            """
        );

    [Test]
    public Task Diagnostic_on_compilation_unit_absorbs_attribute_list_changes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[assembly: System.CLSCompliant(
                true)]↑
            """
        );

    [Test]
    public Task Diagnostic_on_unattributed_compilation_unit_with_using_absorbs_descendant_changes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓using System;
            [Obsolete,
            CLSCompliant(false)] enum E { Value }↑
            """
        );

    [Test]
    public Task Diagnostic_on_compilation_unit_absorbs_multiple_changed_top_level_declarations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[System.Obsolete,
            System.CLSCompliant(false)] enum First { Value }
            [System.Obsolete,
            System.CLSCompliant(false)] enum Second { Value }↑
            """
        );
}
