using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Block;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_constructor_body_retains_first_header_baseline_after_continued_name_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public
                    C()
                    : base()
                ↓{ return; }↑
            }
            """,
            """
            class C
            {
                public
                    C()
                    : base()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_method_body_retains_first_header_baseline_after_continued_header_and_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public
                    void M<T>()
                        where T : class
                ↓{ return; }↑
            }
            """,
            """
            class C
            {
                public
                    void M<T>()
                        where T : class
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AccessorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_accessor_block_preserves_unsupported_host_start_and_exterior_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int P { get ↓{ return 0; }↑ }
            }
            """,
            """
            class C
            {
                int P { get {
                    return 0;
                } }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ParenthesizedLambdaExpressionSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_lambda_block_through_field_preserves_arrow_and_statement_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Action action = () => ↓{ System.GC.KeepAlive(  0  ); }↑;
            }
            """,
            """
            class C
            {
                System.Action action = () => {
                    System.GC.KeepAlive(  0  );
                };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_control_flow_block_preserves_header_and_body_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                {
                    if (true) ↓{ ; }↑
                }
            }
            """,
            """
            class C
            {
                C()
                {
                    if (true) {
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_direct_nested_block_and_attributed_local_function_starts_preserve_preformatted_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓{
                {
                        ;
                    }

                [System.Obsolete]
                    void Local() { }
                }↑
                """,
                """
                {
                    {
                        ;
                    }

                    [System.Obsolete]
                    void Local() { }
                }
                """
            );
}
