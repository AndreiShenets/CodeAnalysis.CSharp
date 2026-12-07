using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.YieldStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_separated_keywords_and_value_of_both_kinds() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M(bool a)
                {
                    yield return 1;

                    yield
                        return 2;

                    yield return
                        3;

                    yield
                        return
                        4;

                    if (a)
                    {
                        yield break;
                    }

                    yield
                        break;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
            typeof(BlockSyntax),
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
    public Task Fix_separated_keywords_and_value_use_baseline_plus_one_and_remove_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M(bool a)
                {
                    ↓yield
                  return 1;↑

                    ↓yield return

                                2;↑

                    ↓yield // keyword
                    return
                            3;↑

                    if (a)
                    {
                        ↓yield

                        break;↑
                    }
                }
            }
            """,
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M(bool a)
                {
                    yield
                        return 1;

                    yield return
                        2;

                    yield // keyword
                        return
                        3;

                    if (a)
                    {
                        yield
                            break;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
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
                System.Collections.Generic.IEnumerable<int> M(bool a, bool b)
                {
                    ↓yield return 1
                            ;↑

                    ↓yield return 2 // keep
                            ;↑

                    if (a)
                    {
                        ↓yield break
                            ;↑
                    }

                    if (b)
                    {
                        ↓yield break // keep
                                ;↑
                    }
                }
            }
            """,
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M(bool a, bool b)
                {
                    yield return 1;

                    yield return 2 // keep
                    ;

                    if (a)
                    {
                        yield break;
                    }

                    if (b)
                    {
                        yield break // keep
                        ;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_parenthesized_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M()
                {
                    ↓yield return(1);↑
                    yield break;
                }
            }
            """,
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M()
                {
                    yield return (1);
                    yield break;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_keywords_and_before_value_and_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M()
                {
                    ↓yield	 return  (1)  ;↑
                    ↓yield  break  ;↑
                }
            }
            """,
            """
            class C
            {
                System.Collections.Generic.IEnumerable<int> M()
                {
                    yield return (1);
                    yield break;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(YieldStatementSyntax),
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
                using System.Collections.Generic;

                class C
                {
                    IEnumerable<int> M()
                    {
                        ↓yield return 0
                            ;↑
                        ↓yield break
                            ;↑
                        yield return 1;
                    }
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    IEnumerable<int> M()
                    {
                        yield return 0;
                        yield break;
                        yield return 1;
                    }
                }
                """
            );
}
