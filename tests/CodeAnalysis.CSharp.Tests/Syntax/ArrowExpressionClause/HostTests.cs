using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrowExpressionClause;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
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

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_lambda_expression_moves_below_trailing_arrow_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Func<int> M() ↓=> () => { return 0; }↑;
            }
            """,
            """
            class C
            {
                System.Func<int> M() =>
                    () =>
                    {
                        return 0;
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            MaxLineLength = 60
        )
    ]
    public Task Fix_host_moved_leading_arrow_joins_expression_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                class C
                {
                    ↓int Compute<T>(T value) where T : struct, System.IComparable<T> =>
                        value switch
                        {
                            _ => 0
                        };↑
                }
                """,
                """
                class C
                {
                    int Compute<T>(T value)
                        where T : struct, System.IComparable<T>
                        => value switch
                        {
                            _ => 0
                        };
                }
                """
            );
}
