using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.AttributeList;

[Skip("All current test classes are temporarily skipped.")]
public class DiscoveryTests
{
    [Test]
    public Task Diagnostic_for_attributed_enum_requiring_list_and_exterior_formatting() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[System.Obsolete,
            System.CLSCompliant(false)] enum E { Value }↑
            """
        );

    [Test]
    public Task No_diagnostic_for_unattributed_enum_interior() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            enum E {
            First, Second
                  }
            """
        );

    [Test]
    public Task Diagnostic_for_multiline_assembly_attribute_argument() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓[assembly: System.CLSCompliant(
                true)]↑
            """
        );

    [Test]
    public Task Diagnostic_for_attributed_enum_after_using_directive() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓using System;
            [Obsolete,
            CLSCompliant(false)] enum E { Value }↑
            """
        );

    [Test]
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
