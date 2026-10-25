using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class OwnershipTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public async Task Root_operation_places_wrapper_start_without_reformatting_child_interior()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                    { System.Console.WriteLine("hello"); }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatEntryStarts(options, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            { System.Console.WriteLine("hello"); }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public async Task Root_operation_is_unchanged_when_only_the_wrapped_child_needs_formatting()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                { System.Console.WriteLine("hello"); }
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatEntryStarts(options, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
            { System.Console.WriteLine("hello"); }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public async Task Child_block_operation_uses_level_zero_without_moving_its_root_boundary()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                    { System.Console.WriteLine("hello"); }
                """
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[0];
        BlockSyntax block = (BlockSyntax)wrapper.Statement;
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        (BlockSyntax result, bool changed) =
            block.ReformatInterior(options, walker, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();

        await Assert.That(result.ToFullString()).IsEqualTo(
            """
                {
                System.Console.WriteLine("hello");
            }
            """
        );
    }

    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public async Task Indentation_context_passes_root_baseline_through_wrapper_and_only_blocks_add_levels()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                        {
                 {
                              System.Console.WriteLine(1);
                   }
                     }
                """
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[0];
        BlockSyntax outer = (BlockSyntax)wrapper.Statement;
        BlockSyntax inner = (BlockSyntax)outer.Statements[0];
        StructuralHonestyIndentationWalker walker = new(CancellationToken.None);

        await Assert.That(walker.GetIndentCount(wrapper)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper.GetFirstToken())).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper.Statement)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(wrapper.Statement.GetFirstToken())).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(outer)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(outer.OpenBraceToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(outer.CloseBraceToken)).IsEqualTo(0u);
        await Assert.That(walker.GetIndentCount(inner)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(inner.GetFirstToken())).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(inner.CloseBraceToken)).IsEqualTo(1u);
        await Assert.That(walker.GetIndentCount(inner.Statements[0])).IsEqualTo(2u);
        await Assert.That(walker.GetIndentCount(inner.Statements[0].GetFirstToken())).IsEqualTo(2u);
    }
}
