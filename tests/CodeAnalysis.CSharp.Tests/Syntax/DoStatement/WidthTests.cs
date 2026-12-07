using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DoStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 33
        )
    ]
    public Task No_diagnostic_for_while_line_with_semicolon_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(33)
            .VerifyAsync(
                """
                class C
                {
                    bool abababababababab;

                    void M()
                    {
                        do
                            continue;
                        while (abababababababab);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 32
        )
    ]
    public Task Fix_while_line_one_above_limit_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                class C
                {
                    bool abababababababab;

                    void M()
                    {
                        ↓do
                            continue;
                        while (abababababababab);↑
                    }
                }
                """,
                """
                class C
                {
                    bool abababababababab;

                    void M()
                    {
                        do
                            continue;
                        while (
                            abababababababab
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 26
        )
    ]
    public Task No_diagnostic_for_unavoidable_condition_width_after_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                class C
                {
                    bool abababababababab;

                    void M()
                    {
                        do
                            continue;
                        while (
                            abababababababab
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DoStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 29
        )
    ]
    public Task Fix_joinable_unary_break_in_condition_breaks_parentheses_without_chopping_call_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(29)
            .VerifyAsync(
                """
                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    void M(int a, int b)
                    {
                        ↓do
                        {
                        }
                        while (!
                            F(a + 1, b + 2));↑
                    }
                }
                """,
                """
                class C
                {
                    static bool F(
                        int a,
                        int b
                    )
                        => false;

                    void M(int a, int b)
                    {
                        do
                        {
                        }
                        while (
                            !F(a + 1, b + 2)
                        );
                    }
                }
                """
            );
}
