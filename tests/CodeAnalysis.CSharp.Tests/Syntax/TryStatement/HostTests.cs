using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TryStatement;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(TryStatementSyntax),
        typeof(GlobalStatementSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_top_level_try_places_block_and_clauses_at_root_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                """
                ↓try
                    {
                        System.Console.WriteLine();
                    }
                    catch (System.Exception)
                    {
                        System.Console.WriteLine();
                    }
                    finally { }↑
                """,
                """
                try
                {
                    System.Console.WriteLine();
                }
                catch (System.Exception)
                {
                    System.Console.WriteLine();
                }
                finally { }
                """
            );
}
