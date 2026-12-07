using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FinallyClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FinallyClauseSyntax),
            typeof(TryStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_block_always_starts_its_own_line_at_finally_baseline_and_gaps_are_removed() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    try
                    { }
                    ↓finally { }↑

                    try
                    { }
                    ↓finally {
                        M();
                    }↑

                    try
                    { }
                    ↓finally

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
                    finally
                    { }

                    try
                    { }
                    finally
                    {
                        M();
                    }

                    try
                    { }
                    finally
                    { }
                }
            }
            """
        );
}
