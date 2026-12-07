using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ThrowStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_separated_value_and_rethrow() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    {
                        if (a)
                        {
                            throw new System.InvalidOperationException();
                        }

                        throw
                            new System.ArgumentException();
                    }
                    catch (System.ArgumentException)
                    {
                        throw;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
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
    public Task Fix_separated_value_uses_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    if (a)
                    {
                        ↓throw

                                new System.InvalidOperationException();↑
                    }

                    ↓throw // value
                    new System.ArgumentException();↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    if (a)
                    {
                        throw
                            new System.InvalidOperationException();
                    }

                    throw // value
                        new System.ArgumentException();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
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
                    try
                    {
                        if (a)
                        {
                            ↓throw new System.InvalidOperationException()
                                    ;↑
                        }

                        ↓throw new System.ArgumentException() // keep
                                ;↑
                    }
                    catch (System.ArgumentException)
                    {
                        ↓throw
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
                    try
                    {
                        if (a)
                        {
                            throw new System.InvalidOperationException();
                        }

                        throw new System.ArgumentException() // keep
                        ;
                    }
                    catch (System.ArgumentException)
                    {
                        throw;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_around_value_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.Exception error)
                {
                    try
                    {
                        ↓throw 	(error)  ;↑
                    }
                    catch
                    {
                        ↓throw 	;↑
                    }
                }
            }
            """,
            """
            class C
            {
                void M(System.Exception error)
                {
                    try
                    {
                        throw (error);
                    }
                    catch
                    {
                        throw;
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_around_value_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.Exception error)
                {
                    ↓throw(error);↑
                }
            }
            """,
            """
            class C
            {
                void M(System.Exception error)
                {
                    throw (error);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ThrowStatementSyntax),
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
                        ↓throw new System.Exception()
                            ;↑
                        M(0);
                    }
                }
                """,
                """
                class C
                {
                    void M(int x)
                    {
                        throw new System.Exception();
                        M(0);
                    }
                }
                """
            );
}
