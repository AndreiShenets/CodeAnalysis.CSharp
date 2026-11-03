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
        typeof(PropertyDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 40
    )]
    public Task No_diagnostic_for_overlong_ref_and_ref_readonly_interiors() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ref System.Int32 LongPropertyName { get; }
                    public abstract ref readonly System.Int32 LongReadonlyPropertyName { get; }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 35
    )]
    public Task Fix_indentation_crossing_width_limit_does_not_split_the_inline_keyword_type_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                abstract class C
                {
                    public abstract ↓ref
                readonly System.Int32↑ P { get; }
                }
                """,
                """
                abstract class C
                {
                    public abstract ref
                        readonly System.Int32 P { get; }
                }
                """
            );
}
