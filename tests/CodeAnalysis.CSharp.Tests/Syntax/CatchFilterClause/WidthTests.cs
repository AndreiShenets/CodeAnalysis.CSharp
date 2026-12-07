using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.CatchFilterClause;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(CatchFilterClauseSyntax),
            typeof(CatchClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 51
        )
    ]
    public Task No_diagnostic_for_separated_filter_line_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(51)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e)
                            when (e.Data != null && e.HResult != 0)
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
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 50
        )
    ]
    public Task Fix_separated_filter_line_one_above_limit_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e)
                            ↓when (e.Data != null && e.HResult != 0)↑
                        { }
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
                        catch (System.Exception e)
                            when (
                                e.Data != null && e.HResult != 0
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
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30
        )
    ]
    public Task Fix_over_width_inline_filter_moves_when_before_declaration_and_filter_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        ↓catch (System.Exception e) when (e.Data != null)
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
                        catch (
                            System.Exception e
                        )
                            when (
                                e.Data != null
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
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 40,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_over_width_guarded_open_paren_line() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e)
                            when // keep
                                (System.Diagnostics.Debugger.IsAttached)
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
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_filter_breaks() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        try
                        { }
                        catch (System.Exception e)
                            when (
                                System.Diagnostics.Debugger.IsAttached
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
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40
        )
    ]
    public Task Fix_joinable_filter_break_moves_filter_like_single_line_input() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class C
                {
                    void M(bool done)
                    {
                        try
                        {
                        }
                        ↓catch (System.Exception) when (!
                            done)
                        {
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M(bool done)
                    {
                        try
                        {
                        }
                        catch (System.Exception)
                            when (!done)
                        {
                        }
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
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task Fix_joinable_unary_break_in_filter_breaks_parentheses_without_chopping_call_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    static bool F(int a, int b)
                        => false;

                    void M(int a, int b)
                    {
                        try
                        {
                        }
                        ↓catch (System.Exception e) when (!
                            F(a + 1, b + 2))
                        {
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    static bool F(int a, int b)
                        => false;

                    void M(int a, int b)
                    {
                        try
                        {
                        }
                        catch (
                            System.Exception e
                        )
                            when (
                                !F(a + 1, b + 2)
                            )
                        {
                        }
                    }
                }
                """
            );
}
