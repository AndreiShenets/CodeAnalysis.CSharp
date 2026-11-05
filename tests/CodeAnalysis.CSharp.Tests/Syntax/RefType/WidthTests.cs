using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 25
    )]
    public Task Fix_deindentation_satisfies_parent_width_without_moving_the_method_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(25)
            .VerifyAsync(
                """
                class C
                {
                    public ↓ref
                                        int↑ GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """,
                """
                class C
                {
                    public ref
                        int GetValue()
                    {
                        throw new System.Exception();
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 18
    )]
    public Task No_diagnostic_for_overlong_ref_and_ref_readonly_interiors() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                abstract class C
                {
                    public
                        abstract
                        ref decimal
                        M();

                    public
                        abstract
                        ref readonly int
                        N();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 18
    )]
    public Task Fix_indentation_crossing_width_limit_does_not_split_the_inline_keyword_type_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(18)
            .VerifyAsync(
                """
                abstract class C
                {
                    public
                        abstract
                        ↓ref
                readonly int↑
                        M();
                }
                """,
                """
                abstract class C
                {
                    public
                        abstract
                        ref
                        readonly int
                        M();
                }
                """
            );
}
