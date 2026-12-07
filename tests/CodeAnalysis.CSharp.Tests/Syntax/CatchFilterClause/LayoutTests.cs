using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchFilterClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_separated_and_guarded_filters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    catch when (a)
                    { }
                    catch (System.InvalidOperationException)
                        when (
                            a
                            && b
                        )
                    { }
                    catch (System.Exception)
                        when // keep
                            (
                                a
                                && b
                            )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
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
    public Task Fix_whitespace_only_when_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        ↓when

                    (a)↑
                    { }
                    catch (System.Exception)
                        ↓when // keep
                        (a)↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        when (a)
                    { }
                    catch (System.Exception)
                        when // keep
                            (a)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_open_paren_break_uses_filter_baselines_and_separates_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        ↓when (

                                a)↑
                    { }
                    catch (System.Exception)
                        ↓when (
                            a
                                )↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        when (
                            a
                        )
                    { }
                    catch (System.Exception)
                        when (
                            a
                        )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_multiline_expression_or_comment_before_close_paren_expands_filter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        ↓when (a
                            && b)↑
                    { }
                    catch (System.Exception)
                        ↓when (a // keep
                        )↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    catch (System.InvalidOperationException)
                        when (
                            a
                            && b
                        )
                    { }
                    catch (System.Exception)
                        when (
                            a // keep
                        )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_multiline_expression_separates_expression_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    catch (System.Exception)
                        ↓when // keep
                            (a
                                && b)↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    catch (System.Exception)
                        when // keep
                            (
                                a
                                && b
                            )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_filter_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    catch ↓when(b)↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    catch when (b)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_filter_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    catch ↓when	 ( b )↑
                    { }
                }
            }
            """,
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    catch when (b)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_condition_break_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool done;

                void M()
                {
                    try
                    { }
                    catch (System.Exception) when (↓!
                        done↑)
                    { }
                }
            }
            """,
            """
            class C
            {
                bool done;

                void M()
                {
                    try
                    { }
                    catch (System.Exception) when (!done)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            IndentSize = 6
        )
    ]
    public Task Fix_authored_break_before_close_paren_expands_filter_with_expression_one_level_after_when() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithIndentSize(6)
            .VerifyAsync(
                """
                class C
                {
                      void M()
                      {
                            try
                            {
                            }
                            catch (System.Exception e)
                                  ↓when (e != null
                                  )↑
                            {
                            }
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
                            }
                            catch (System.Exception e)
                                  when (
                                        e != null
                                  )
                            {
                            }
                      }
                }
                """
            );
}
