using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_and_separated_catch_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try { } catch (System.Exception e) when (e.Data != null) { }

                    try
                    { }
                    catch when (a) { }
                    catch (System.InvalidOperationException)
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
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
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

                        (System.Exception) { }↑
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
                    catch (System.Exception) { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_comment_guarded_open_paren_uses_catch_baseline_and_moves_block_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch // keep
                        (System.Exception) { }↑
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
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_multiline_block_moves_below_header_at_catch_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓catch (System.InvalidOperationException) {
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
                    {
                        M();
                    }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_breaks_before_when_and_block_are_kept_and_gaps_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a)
                {
                    try
                    { }
                    ↓catch (System.Exception e)

                    when (e.Data != null) { }↑
                    ↓catch
                    when (a) { }↑
                    ↓catch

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
                    catch
                    { }
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(CatchClauseSyntax),
        typeof(TryStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_declaration_or_filter_moves_when_to_catch_baseline_plus_one_and_block_below() =>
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
                        ) { }↑
                    ↓catch (
                        System.Exception
                    ) when (a) { }↑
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
}
