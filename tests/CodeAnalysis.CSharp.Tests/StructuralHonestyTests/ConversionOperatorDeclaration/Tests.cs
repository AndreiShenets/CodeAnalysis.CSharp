using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConversionOperatorDeclaration;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_unsupported_expression_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public static implicit operator int(C value) =>
            0;
            }
            """
        );
}
