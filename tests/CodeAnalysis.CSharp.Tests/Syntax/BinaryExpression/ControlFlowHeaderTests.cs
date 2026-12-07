using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BinaryExpression;

public class ControlFlowHeaderTests
{
    [Test]
    [
        TestArea(
            typeof(BinaryExpressionSyntax),
            typeof(WhileStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_while_header_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    ↓while (isA && isB && isC && isD)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    while (
                        isA
                        && isB
                        && isC
                        && isD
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
            typeof(BinaryExpressionSyntax),
            typeof(DoStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_do_header_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    ↓do
                    {
                    }
                    while (isA && isB && isC && isD);↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    do
                    {
                    }
                    while (
                        isA
                        && isB
                        && isC
                        && isD
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BinaryExpressionSyntax),
            typeof(LockStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_lock_header_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(object first, object second, object third, object fourth)
                {
                    ↓lock (first ?? second ?? third ?? fourth)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(object first, object second, object third, object fourth)
                {
                    lock (
                        first
                        ?? second
                        ?? third
                        ?? fourth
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
            typeof(BinaryExpressionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_switch_header_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    ↓switch (isA && isB && isC && isD)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    switch (
                        isA
                        && isB
                        && isC
                        && isD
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
            typeof(BinaryExpressionSyntax),
            typeof(CatchFilterClauseSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_catch_filter_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    try
                    {
                    }
                    ↓catch when (isA && isB && isC && isD)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    try
                    {
                    }
                    catch
                        when (
                            isA
                            && isB
                            && isC
                            && isD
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
            typeof(BinaryExpressionSyntax),
            typeof(ForStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_for_header_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    ↓for (var i = 0; isA && isB && isC && isD; i++)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    for (
                        var i = 0;
                        isA
                        && isB
                        && isC
                        && isD;
                        i++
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
            typeof(BinaryExpressionSyntax),
            typeof(CasePatternSwitchLabelSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_case_when_chops_unit_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    switch (1)
                    {
                        ↓case int n when isA && isB && isC && isD:↑
                            break;
                    }
                }
            }
            """,
            """
            class C
            {
                void M(bool isA, bool isB, bool isC, bool isD)
                {
                    switch (1)
                    {
                        case int n
                        when
                            isA
                            && isB
                            && isC
                            && isD
                        :
                            break;
                    }
                }
            }
            """
        );
}
