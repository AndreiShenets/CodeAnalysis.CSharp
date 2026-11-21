using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefStructConstraint;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(RefStructConstraintSyntax),
        typeof(AllowsConstraintClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 21
    )]
    public Task No_diagnostic_for_overlong_ref_struct_without_owned_width_reduction()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(21);

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        return test.VerifyAsync(
            """
            class C<T>
                where T
                    : allows
                        ref struct
            { }
            """
        );
    }
}
