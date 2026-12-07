using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.QualifiedName;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task No_diagnostic_for_overlong_name_without_dot_split() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    System.Collections.Specialized.StringCollection
                        value;
                }
                """
            );
}
