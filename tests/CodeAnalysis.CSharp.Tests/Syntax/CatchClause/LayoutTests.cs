using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_chopped_blocks_with_inline_and_separated_filters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    catch when (a)
                    { }
                    catch (System.Exception e) when (e.Data != null)
                    { }
                    catch (System.Exception e)
                        when (e.Data != null)
                    {
                        M(a);
                    }
                    catch
                    {
                        M(a);
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_compact_and_multiline_blocks_always_start_their_own_line_at_catch_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch (System.InvalidOperationException) { }↑
                    ↓catch (System.Exception) {
                        M();
                    }↑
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
                    catch (System.InvalidOperationException)
                    { }
                    catch (System.Exception)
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
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_catch_open_paren_break_joins_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch

                        (System.Exception)
                    { }↑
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
                    catch (System.Exception)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_comment_guarded_open_paren_indents_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch // keep
                    (System.Exception)
                    { }↑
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
                    catch // keep
                        (System.Exception)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_when_uses_catch_baseline_plus_one_and_gaps_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    ↓catch (System.Exception e)

                    when (e.Data != null)
                    { }↑
                    ↓catch
                    when (a)

                    { }↑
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
                    catch (System.Exception e)
                        when (e.Data != null)
                    { }
                    catch
                        when (a)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_declaration_or_filter_moves_when_to_catch_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    try
                    { }
                    ↓catch (System.InvalidOperationException) when (
                            a
                            && b
                        )
                    { }↑
                    ↓catch (
                        System.Exception
                    ) when (a)
                    { }↑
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
                    catch (
                        System.Exception
                    )
                        when (a)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_between_catch_declaration_and_filter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    ↓catch(System.Exception) when (b)
                    { }↑
                    ↓catch (System.Exception)when (b)
                    { }↑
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
                    catch (System.Exception) when (b)
                    { }
                    catch (System.Exception) when (b)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(CatchClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_catch_declaration_and_filter() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool b)
                {
                    try
                    { }
                    ↓catch	 (System.Exception)  when (b)
                    { }↑
                    ↓catch  when (b)
                    { }↑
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
                    catch (System.Exception) when (b)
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
            typeof(CatchDeclarationSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            IndentSize = 1,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_multiline_declaration_moves_type_below_paren_at_indent_size_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithIndentSize(1)
            .VerifyAsync(
                """
                class C
                {
                 void M()
                 {
                  try
                  {
                  }
                  catch // keep
                   ↓(System.Exception // keep
                    e)↑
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
                  catch // keep
                   (
                    System.Exception // keep
                     e
                   )
                  {
                  }
                 }
                }
                """
            );
}
