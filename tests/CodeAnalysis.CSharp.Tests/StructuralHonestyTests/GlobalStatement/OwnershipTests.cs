using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Testing;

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

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        await AssertCompilesAsync(root);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatEntryStarts(options, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await AssertCompilesAsync(result);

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

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        await AssertCompilesAsync(root);

        (CompilationUnitSyntax result, bool changed) =
            root.ReformatEntryStarts(options, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsFalse();
        await AssertCompilesAsync(result);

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

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        await AssertCompilesAsync(root);

        (BlockSyntax result, bool changed) =
            block.ReformatInterior(options, walker, SyntaxFactory.LineFeed, CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await AssertCompilesAsync(root.ReplaceNode(block, result));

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

        FormatterTestMetadata.ValidateCurrentCase(new FormattingOptions(120, IndentStyle.Space, 4, null), AssertionKind.DirectOperation);
        await AssertCompilesAsync(root);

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

    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.DirectOperation,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public async Task Wrapper_traversal_preserves_authored_boundary_when_descendants_need_no_changes()
    {
        CompilationUnitSyntax root =
            SyntaxFactory.ParseCompilationUnit(
                """
                    System.Console.WriteLine(1);
                """
            );

        GlobalStatementSyntax wrapper = (GlobalStatementSyntax)root.Members[0];
        FormattingOptions options = new(120, IndentStyle.Space, 4, null);
        StructuralHonestySyntaxRewriter rewriter = new(root, options, CancellationToken.None);

        FormatterTestMetadata.ValidateCurrentCase(options, AssertionKind.DirectOperation);
        await AssertCompilesAsync(root);

        SyntaxNode? result = rewriter.Visit(wrapper);

        await Assert.That(StructuralHonesty.SupportedKinds.Contains(SyntaxKind.GlobalStatement)).IsFalse();
        await Assert.That(wrapper.AttributeLists.Count).IsEqualTo(0);
        await Assert.That(wrapper.Modifiers.Count).IsEqualTo(0);
        await Assert.That(wrapper.ToFullString()).IsEqualTo(wrapper.Statement.ToFullString());
        await Assert.That(rewriter.ChangesApplied).IsFalse();

        await Assert.That(result!.ToFullString()).IsEqualTo(
            """
                System.Console.WriteLine(1);
            """
        );
    }

    private static async Task AssertCompilesAsync(CompilationUnitSyntax root)
    {
        CSharpCompilation compilation =
            CSharpCompilation.Create(
                "WrapperFixture",
                [root.SyntaxTree],
                await ReferenceAssemblies.Default.ResolveAsync(LanguageNames.CSharp, CancellationToken.None),
                new CSharpCompilationOptions(OutputKind.ConsoleApplication)
            );

        await Assert.That(
            string.Join("\n", compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
        ).IsEqualTo(string.Empty);
    }
}
