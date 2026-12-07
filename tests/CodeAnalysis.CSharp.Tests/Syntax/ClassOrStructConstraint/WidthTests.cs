using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassOrStructConstraint;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ClassOrStructConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 16
        )
    ]
    public Task No_diagnostic_for_overlong_class_constraint_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(16)
            .VerifyAsync(
                """
                #nullable enable
                class Outer
                {
                    class C<T>
                        where T
                            : class?
                    { }
                }
                """
            );
}
