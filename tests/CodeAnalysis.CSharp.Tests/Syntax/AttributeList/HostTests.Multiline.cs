using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(TypeParameterSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_compact_attributed_entries_and_lambda_in_multiline_containers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M([System.Runtime.InteropServices.In] int value) { }
                System.Func<int> f = [System.Obsolete] () => 0;
            }

            interface I<[A] out T> { }

            class AAttribute : System.Attribute { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Root attribute sequence stays separated from following multiline member"
    )]
    public Task No_diagnostic_for_separated_compilation_unit_attributes_before_multiline_member() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            [assembly: CLSCompliant(false)]
            [module: System.Security.UnverifiableCode]

            class C
            {
                int field;
            }

            class Neighbor
            {
            }
            """
        );
}
