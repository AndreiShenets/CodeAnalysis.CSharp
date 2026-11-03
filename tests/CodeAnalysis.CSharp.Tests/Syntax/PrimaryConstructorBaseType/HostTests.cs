using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_record_class_attachment_preserves_empty_lists_and_exterior_terminators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                record B(int Value = 0);

                record class C(int Value)
                    : ↓B
                (Value)↑;

                record Empty()
                    : ↓B
                    (  )↑;
                """,
                """
                record B(int Value = 0);

                record class C(int Value)
                    : B(Value);

                record Empty()
                    : B(  );
                """
            );
}
