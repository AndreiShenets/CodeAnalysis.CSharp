using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AttributeList;

public partial class HostTests
{
    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Root attribute sequence stays separated from following multiline member"
        )
    ]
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
