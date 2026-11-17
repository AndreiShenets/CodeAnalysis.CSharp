using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IfStatement;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 30
    )]
    public Task No_diagnostic_for_overlong_aligned_condition_where_moving_gains_no_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if (!!!!!!!!!!!!!!!!!!!!a)
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(ElseClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 28
    )]
    public Task Fix_overlong_else_if_condition_breaks_after_open_paren_and_before_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(28)
            .VerifyAsync(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if (a)
                        {
                        }
                        else ↓if (a && b && a)
                        {
                        }↑
                    }
                }
                """,
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if (a)
                        {
                        }
                        else if (
                            a && b && a
                        )
                        {
                        }
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 30,
        ExplicitUniqueAttribute = "Unspaced if( is a narrow left part"
    )]
    public Task No_diagnostic_for_overlong_condition_after_unspaced_paren_where_moving_gains_no_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(bool a, bool b)
                    {
                        if(!!!!!!!!!!!!!!!!!!!!a)
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(IfStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 30,
        ExplicitUniqueAttribute = "Inline tab makes if left part wider than indent_size"
    )]
    public Task Fix_overlong_condition_after_tabbed_paren_breaks_because_left_part_is_not_narrow() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class C
                {
                    void M(bool a)
                    {
                        ↓if	(!!!!!!!!!!!!!!!!!!!!a)
                            return;↑
                    }
                }
                """,
                """
                class C
                {
                    void M(bool a)
                    {
                        if	(
                            !!!!!!!!!!!!!!!!!!!!a
                        )
                            return;
                    }
                }
                """
            );
}
