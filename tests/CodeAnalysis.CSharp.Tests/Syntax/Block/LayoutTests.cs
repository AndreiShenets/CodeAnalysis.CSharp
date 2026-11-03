using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Block;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task No_diagnostic_for_compact_empty_multiline_empty_and_grouped_statements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() {}
                C(int value) { }

                C(string value)
                {
                }

                C(bool value)
                {
                    System.GC.KeepAlive(value);


                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_direct_statements_sharing_brace_and_statement_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{ System.GC.KeepAlive(this); ; return; }↑
            }
            """,
            """
            class C
            {
                C()
                {
                    System.GC.KeepAlive(this);
                    ;
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_statement_on_opener_line_when_closer_is_already_separate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{ return; // explanation
                }↑
            }
            """,
            """
            class C
            {
                C()
                {
                    return; // explanation
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_black_box_starts_and_multiline_statement_gaps_preserve_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{
            goto label;
            label: System.GC.KeepAlive(this);
            string text = @"literal
             exact";
            if (false)
              System.GC.KeepAlive(text);
            return;
                 }↑
            }
            """,
            """
            class C
            {
                C()
                {
                    goto label;
                    label: System.GC.KeepAlive(this);

                    string text = @"literal
             exact";

                    if (false)
              System.GC.KeepAlive(text);

                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_empty_multiline_interior_removes_gaps_without_joining_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{


                 }↑
            }
            """,
            """
            class C
            {
                C()
                {
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_brace_edge_gaps_preserve_exact_single_line_statement_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{

            // first

            System.GC.KeepAlive(this);


            // next

            return;

            // end

                }↑
            }
            """,
            """
            class C
            {
                C()
                {
                    // first
                    System.GC.KeepAlive(this);


                    // next

                    return;
                    // end
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_comment_only_boundaries_use_content_baseline_and_preserve_exterior_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{  /* opener
             exact */ // attached

            // closer

            }↑ /* exterior
             unchanged */
            }
            """,
            """
            class C
            {
                C()
                {  /* opener
             exact */ // attached
                    // closer
                } /* exterior
             unchanged */
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Directive,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_brace_gaps_stop_at_directive_partitions() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{

            #region Work

            return;

            #endregion

                }↑
            }
            """,
            """
            class C
            {
                C()
                {
            #region Work

                    return;

            #endregion
                }
            }
            """
        );
}
