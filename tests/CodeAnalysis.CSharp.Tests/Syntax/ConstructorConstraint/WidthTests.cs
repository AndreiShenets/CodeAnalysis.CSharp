using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorConstraint;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ConstructorConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Empty,
            MaxLineLength = 14
        )
    ]
    public Task No_diagnostic_for_overlong_constructor_constraint_without_owned_width_reduction() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(14)
            .VerifyAsync(
                """
                class C<T>
                    where T
                        : new()
                { }
                """
            );
}
