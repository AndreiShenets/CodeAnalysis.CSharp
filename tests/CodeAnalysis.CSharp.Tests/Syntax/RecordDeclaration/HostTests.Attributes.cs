using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RecordDeclaration;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Preformatted multiline body separates its attribute while the compact neighbor stays inline"
    )]
    public Task Fix_multiline_record_body_separates_attribute_and_preserves_compact_neighbor() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete] record R
                {
                    int P { get; init; }
                }↑

                [System.Obsolete] record Compact;
                """,
                """
                [System.Obsolete]
                record R
                {
                    int P { get; init; }
                }

                [System.Obsolete] record Compact;
                """
            );
}
