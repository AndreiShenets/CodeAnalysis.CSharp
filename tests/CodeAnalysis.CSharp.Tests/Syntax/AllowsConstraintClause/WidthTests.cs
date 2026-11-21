using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AllowsConstraintClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(AllowsConstraintClauseSyntax),
        typeof(TypeParameterConstraintClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 24
    )]
    public Task No_diagnostic_for_overlong_allows_line_without_owned_width_reduction()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(24);

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        return test.VerifyAsync(
            """
            class C<T>
                where T
                    : allows ref struct
            { }
            """
        );
    }
}
