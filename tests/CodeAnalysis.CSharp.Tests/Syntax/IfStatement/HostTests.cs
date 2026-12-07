using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.IfStatement;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(IfStatementSyntax),
            typeof(GlobalStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_top_level_if_chops_embedded_statement_from_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓if (args.Length > 0) return;↑
                """,
                """
                if (args.Length > 0)
                    return;
                """
            );

    [Test]
    [
        TestArea(
            typeof(IfStatementSyntax),
            typeof(IfStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_nested_unbraced_if_keeps_dangling_else_with_inner_if() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    ↓if (a) if (b) M(a, b); else return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                        if (b)
                            M(a, b);
                        else
                            return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IfStatementSyntax),
            typeof(ElseClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_else_if_multiline_condition_also_starts_after_open_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    if (a)
                    {
                    }
                    else ↓if (a
                        && b)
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
                        a
                        && b
                    )
                    {
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(IfStatementSyntax),
            typeof(LabeledStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_labeled_if_starts_its_own_line_and_aligns_its_multiline_condition() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool a, bool b)
                {
                    goto label;

                ↓label: if (a
                        && b)
                        return;↑
                }
            }
            """,
            """
            class C
            {
                void M(bool a, bool b)
                {
                    goto label;

                label:
                    if (a
                        && b
                    )
                        return;
                }
            }
            """
        );
}
