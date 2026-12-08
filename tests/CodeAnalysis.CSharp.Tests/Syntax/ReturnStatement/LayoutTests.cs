using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ReturnStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_separated_value_and_multiline_value_at_statement_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task<int> M(bool a, bool b, System.Threading.Tasks.Task<int> t)
                {
                    if (a)
                    {
                        return 1;
                    }

                    if (b)
                    {
                        return
                            await t;
                    }

                    return await System.Threading.Tasks.Task.FromResult(
                        1
                    );
                }

                void N()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_value_uses_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(bool a)
                {
                    if (a)
                    {
                        ↓return

                                1;↑
                    }

                    ↓return // value
                    2;↑
                }
            }
            """,
            """
            class C
            {
                int M(bool a)
                {
                    if (a)
                    {
                        return
                            1;
                    }

                    return // value
                        2;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_whitespace_only_terminator_break_joins_but_comment_keeps_terminator_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                async System.Threading.Tasks.Task<int> M(bool a, bool b)
                {
                    if (a)
                    {
                        ↓return 1
                                ;↑
                    }

                    if (b)
                    {
                        ↓return 2 // keep
                                ;↑
                    }

                    ↓return await System.Threading.Tasks.Task.FromResult(
                        3
                    )
                        ;↑
                }

                void N()
                {
                    ↓return
                        ;↑
                }
            }
            """,
            """
            class C
            {
                async System.Threading.Tasks.Task<int> M(bool a, bool b)
                {
                    if (a)
                    {
                        return 1;
                    }

                    if (b)
                    {
                        return 2 // keep
                        ;
                    }

                    return await System.Threading.Tasks.Task.FromResult(
                        3
                    );
                }

                void N()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_around_value_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x)
                {
                    ↓return 	(x)  ;↑
                }

                void N()
                {
                    ↓return 	;↑
                }
            }
            """,
            """
            class C
            {
                int M(int x)
                {
                    return (x);
                }

                void N()
                {
                    return;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_missing_whitespace_around_value_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x)
                {
                    ↓return(x);↑
                }
            }
            """,
            """
            class C
            {
                int M(int x)
                {
                    return (x);
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_semicolon_break_adds_no_blank_line_after_statement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M(int x)
                    {
                        if (x > 0)
                        {
                            ↓return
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
                        if (x > 0)
                        {
                            return;
                            M(0);
                        }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_breaks_after_return_for_conditional_with_multiline_leading_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    bool Check(bool value) => value;

                    int M(bool firstCondition, bool secondCondition, bool thirdCondition, int value)
                    {
                        if (firstCondition)
                        {
                            return ↓firstCondition
                                && secondCondition
                                ? value
                                : 0↑;
                        }

                        if (secondCondition)
                        {
                            ↓return (
                                firstCondition
                                && secondCondition
                            )
                            || thirdCondition
                                ? value
                                : 0;↑
                        }

                        ↓return Check(
                            firstCondition
                        )
                        || secondCondition
                            ? value
                            : 0;↑
                    }
                }
                """,
                """
                class C
                {
                    bool Check(bool value) => value;

                    int M(bool firstCondition, bool secondCondition, bool thirdCondition, int value)
                    {
                        if (firstCondition)
                        {
                            return firstCondition
                                && secondCondition
                                    ? value
                                    : 0;
                        }

                        if (secondCondition)
                        {
                            return
                                (
                                    firstCondition
                                    && secondCondition
                                )
                                || thirdCondition
                                    ? value
                                    : 0;
                        }

                        return
                            Check(
                                firstCondition
                            )
                            || secondCondition
                                ? value
                                : 0;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ReturnStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_inline_return_with_single_line_conditional_condition() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M(bool condition, int value)
                {
                    return condition
                        ? value
                        : 0;
                }
            }
            """
        );
}
