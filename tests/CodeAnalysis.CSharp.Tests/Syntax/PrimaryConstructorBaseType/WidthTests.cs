using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Single
    )]
    public Task Fix_required_join_precedes_width_and_keeps_fitting_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class B(int value) { }

                class C(int value)
                    : ↓B
                                                                (value)↑
                { }
                """,
                """
                class B(int value) { }

                class C(int value)
                    : B(value)
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_unavoidable_type_width_without_splitting_attachment_or_type() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class B<T> { }

                class C()
                    : B<System.Collections.Generic.Dictionary<int, int>>()
                { }
                """
            );
}
