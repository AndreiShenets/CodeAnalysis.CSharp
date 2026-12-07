using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_header_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (value + value)
                        {
                            default:
                                break;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 29
        )
    ]
    public Task Fix_header_one_above_limit_breaks_inside_parens() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        ↓switch (value + value)
                        {
                            default:
                                break;
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M(int value)
                    {
                        switch (
                            value + value
                        )
                        {
                            default:
                                break;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_unavoidable_width_after_paren_break_or_without_owned_parens() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(int value)
                    {
                        switch (
                            ((((((((((((value))))))))))))
                        )
                        {
                            default:
                                break;
                        }

                        switch (value, value, value)
                        {
                            default:
                                break;
                        }
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(SwitchStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 28
        )
    ]
    public Task Fix_joinable_unary_break_in_expression_breaks_parentheses_without_chopping_call_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    static int G(
                        int a,
                        int b
                    )
                        => 0;

                    void M(int a, int b)
                    {
                        ↓switch (-
                            G(a + 1, b + 2))
                        {
                            default:
                                break;
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    static int G(
                        int a,
                        int b
                    )
                        => 0;

                    void M(int a, int b)
                    {
                        switch (
                            -G(a + 1, b + 2)
                        )
                        {
                            default:
                                break;
                        }
                    }
                }
                """
            );
}
