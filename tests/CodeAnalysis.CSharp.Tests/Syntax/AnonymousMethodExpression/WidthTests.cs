using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AnonymousMethodExpression;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AnonymousMethodExpressionSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Empty
    )]
    public Task Fix_overlong_compact_block_body_moves_below_header_before_parameter_list_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Action<int> f =
                            ↓static delegate (int value) { }↑;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Action<int> f =
                            static delegate (int value)
                            { };
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(AnonymousMethodExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 44,
        Items = ItemCount.Empty
    )]
    public Task No_diagnostic_for_compact_block_body_at_line_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Action<int> f =
                            static delegate (int value) { };
                    }
                }
                """
            );
}
