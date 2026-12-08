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
                C() { }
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
        Items = ItemCount.Single
    )]
    public Task Fix_statement_on_opener_line_when_closer_is_already_separate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C()
                ↓{ return;
                }↑
            }
            """,
            """
            class C
            {
                C()
                {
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
            string text =
                @"literal
             exact";
            if (false)
              System.GC.KeepAlive(text);
            return; }↑
            }
            """,
            """
            class C
            {
                C()
                {
                    goto label;

                label:
                    System.GC.KeepAlive(this);

                    string text =
                        @"literal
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

            System.GC.KeepAlive(this);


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
                    System.GC.KeepAlive(this);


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
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_missing_whitespace_inside_empty_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C() ↓{}↑
            }
            """,
            """
            class C
            {
                C() { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_excess_whitespace_inside_empty_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C() ↓{	 }↑
            }
            """,
            """
            class C
            {
                C() { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_unary_break_adds_no_blank_line_after_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        int a = ↓-
                            1↑;
                        int b = 2;
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        int a = -1;
                        int b = 2;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(MethodDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task No_diagnostic_for_using_declaration_spacing_and_grouping() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                {
                    using System.IO.Stream a = s;
                    await using System.IO.Stream b = s;

                    using System.IO.Stream c = s;

                    using System.IO.Stream d =
                        s;

                    using System.IO.Stream e = s;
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
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_using_declaration_gaps_around_single_line_groups_and_multiline_usings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                ↓{
                    System.GC.KeepAlive(s);
                    using System.IO.Stream a = s;
                    await using System.IO.Stream b = s;
                    using System.IO.Stream c =
                        s;
                    using System.IO.Stream d = s;
                    System.GC.KeepAlive(d);
                }↑
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task M(System.IO.Stream s)
                {
                    System.GC.KeepAlive(s);

                    using System.IO.Stream a = s;
                    await using System.IO.Stream b = s;

                    using System.IO.Stream c =
                        s;

                    using System.IO.Stream d = s;

                    System.GC.KeepAlive(d);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_inserts_blank_line_before_return_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x)
                ↓{
                    x++;
                    return x;
                }↑

                int FirstOnly(int x)
                {
                    return x;
                }

                System.Collections.Generic.IEnumerable<int> Yielding()
                {
                    yield return 1;
                    yield return 2;
                }
            }
            """,
            """
            class C
            {
                int M(int x)
                {
                    x++;

                    return x;
                }

                int FirstOnly(int x)
                {
                    return x;
                }

                System.Collections.Generic.IEnumerable<int> Yielding()
                {
                    yield return 1;
                    yield return 2;
                }
            }
            """
        );
}
