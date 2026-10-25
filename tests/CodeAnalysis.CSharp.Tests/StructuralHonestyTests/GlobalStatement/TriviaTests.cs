using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GlobalStatement;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(GlobalStatementSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_root_comments_and_entry_starts_preserves_authored_grouping_and_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """

                    // header

                    ↓System.Console.WriteLine(1); // first


                    // next entry

                    System.Console.WriteLine(2);↑
                """,
                """

                // header

                System.Console.WriteLine(1); // first


                // next entry

                System.Console.WriteLine(2);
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
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_block_boundaries_preserves_directives_and_inactive_if_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                    ↓{
                  #if ACTIVE
                   System.Console.WriteLine(1);
                  #else
                   System.Console.WriteLine(2);
                  #endif
                }↑
                """,
                """
                {
                  #if ACTIVE
                   System.Console.WriteLine(1);
                  #else
                    System.Console.WriteLine(2);
                  #endif
                }
                """
            );

    // Intentionally the same TestArea as the opposite symbol configuration: the vocabulary
    // cannot describe preprocessor symbols or which branch's disabled text must be preserved.
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_block_boundaries_preserves_directives_and_inactive_else_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .WithPreprocessorSymbols("ACTIVE")
            .VerifyAsync(
                """
                    ↓{
                  #if ACTIVE
                   System.Console.WriteLine(1);
                  #else
                   System.Console.WriteLine(2);
                  #endif
                }↑
                """,
                """
                {
                  #if ACTIVE
                    System.Console.WriteLine(1);
                  #else
                   System.Console.WriteLine(2);
                  #endif
                }
                """
            );

    // This list-normalization area also occurs beneath an unsupported if interior in LayoutTests.
    // Literal/trivia preservation is a distinct claim not represented by TestArea's identity.
    [Test]
    [TestArea(
        typeof(ArgumentListSyntax),
        typeof(InvocationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task Fix_child_lists_preserves_verbatim_and_raw_literal_bytes_when_root_moves() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .AsConsoleApplication()
            .VerifyAsync(
                """"
                    ↓System.Console.WriteLine(@"first
                  exact");
                    System.Console.WriteLine("""
                        raw
                          exact
                        """);↑
                """",
                """"
                System.Console.WriteLine(
                    @"first
                  exact"
                );
                System.Console.WriteLine(
                    """
                        raw
                          exact
                        """
                );
                """"
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_generated_top_level_block_even_when_root_and_child_need_formatting() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                // <auto-generated/>
                    { System.Console.WriteLine(1); }
                """
            );
}
