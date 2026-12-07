using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.VariableDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(EventFieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_event_field_declarators_chop_at_event_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                event ↓System.Action First, Second↑;
            }
            """,
            """
            class C
            {
                event System.Action First,
                    Second;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(LocalDeclarationStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_local_declarators_chop_at_statement_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓int first = 1, second = 2↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    int first = 1,
                        second = 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(ForStatementSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_for_declarators_chop_at_statement_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    ↓for (int i = 0, j = 10; i < j; i++)
                    {
                    }↑
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    for (
                        int i = 0,
                            j = 10;
                        i < j;
                        i++
                    )
                    {
                    }
                }
            }
            """
        );
}
