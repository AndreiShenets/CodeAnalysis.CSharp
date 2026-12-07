using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ContinueStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_compact_and_guarded_terminators() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            continue;
                        }

                        continue // keep
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_terminator_break_joins_but_comment_keeps_terminator_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            ↓continue
                                ;↑
                        }

                        ↓continue // keep
                                ;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    while (true)
                    {
                        if (a)
                        {
                            continue;
                        }

                        continue // keep
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    while (true)
                    {
                        ↓continue 	;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    while (true)
                    {
                        continue;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(IfStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_label_name_uses_baseline_plus_one_and_terminator_break_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] a)
                {
                outer:
                    foreach (int x in a)
                    {
                        foreach (int y in a)
                        {
                            if (y > 1)
                                ↓continue

                                        outer
                                ;↑

                            if (y > 2)
                                ↓continue // target
                                outer;↑
                        }
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int[] a)
                {
                outer:
                    foreach (int x in a)
                    {
                        foreach (int y in a)
                        {
                            if (y > 1)
                                continue
                                    outer;

                            if (y > 2)
                                continue // target
                                    outer;
                        }
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(IfStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_around_label_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int[] a)
                {
                outer:
                    foreach (int x in a)
                    {
                        foreach (int y in a)
                        {
                            if (y > 1)
                                ↓continue 	 outer  ;↑
                        }
                    }
                }
            }
            """,
            """
            class C
            {
                void M(int[] a)
                {
                outer:
                    foreach (int x in a)
                    {
                        foreach (int y in a)
                        {
                            if (y > 1)
                                continue outer;
                        }
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ContinueStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_semicolon_break_adds_no_blank_line_after_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        while (true)
                        {
                            ↓continue
                                ;↑
                            M(0);
                        }
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        while (true)
                        {
                            continue;
                            M(0);
                        }
                    }
                }
                """
            );
}
