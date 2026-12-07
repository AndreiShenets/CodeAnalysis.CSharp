using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TryStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TryStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_compact_try_separates_its_block_after_finally_block_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try { } ↓finally { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    finally
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TryStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_separated_blocks_and_clauses_at_try_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    {
                    }
                    catch (System.InvalidOperationException)
                    {
                        M();
                    }
                    catch (System.Exception)
                    { }
                    finally
                    {
                        M();
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TryStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_try_with_statement_places_block_and_clauses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓try { M(); } catch (System.Exception) { } finally { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    try
                    {
                        M();
                    }
                    catch (System.Exception)
                    { }
                    finally
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TryStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_authored_clause_break_separates_compact_try_block_and_inline_clause() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓try { }
                    catch { } finally { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    catch
                    { }
                    finally
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TryStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_clause_starts_remove_gaps_and_use_try_baseline_with_leading_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓try

                    {
                        M();
                    }

                        // Log failures.

                        catch (System.Exception) { }

                finally { }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    try
                    {
                        M();
                    }
                    // Log failures.
                    catch (System.Exception)
                    { }
                    finally
                    { }
                }
            }
            """
        );
}
