using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrowExpressionClause;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_join_after_preplaced_initializer_preserves_host_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                    : base()
                    ↓=>


                        System.GC.KeepAlive(this)↑
                ;
            }
            """,
            """
            class C
            {
                C()
                    : base()
                    => System.GC.KeepAlive(this)
                ;
            }
            """
        );
}
