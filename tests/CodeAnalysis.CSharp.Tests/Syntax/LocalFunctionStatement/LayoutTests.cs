using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LocalFunctionStatement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(LocalFunctionStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    [Skip(
        "Re-enable when local-function attribute placement reports original-tree diagnostics instead of AD0001: "
        + "https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132"
    )]
    public Task Fix_local_function_sequence_at_statement_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough]
                static void Local() { }↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        [System.Obsolete]
                        [System.Diagnostics.DebuggerStepThrough]
                        static void Local() { }
                    }
                }
                """
            );
}
