using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachVariableStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 43
        )
    ]
    public Task No_diagnostic_for_sync_and_async_headers_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    (int, string)[] pairs;
                    IAsyncEnumerable<(int, string)> rows;

                    async Task M()
                    {
                        foreach (var (key, value) in pairs)
                            continue;

                        await foreach ((var id, _) in rows)
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 42
        )
    ]
    public Task Fix_headers_one_above_limit_expand_without_moving_foreach_below_await() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    (int, string)[] pairs;
                    IAsyncEnumerable<(int, string)> rows;

                    async Task M()
                    {
                        ↓foreach (var (key, value) in pairs)
                            continue;↑

                        ↓await foreach ((var id, _) in rows)
                            continue;↑
                    }
                }
                """,
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    (int, string)[] pairs;
                    IAsyncEnumerable<(int, string)> rows;

                    async Task M()
                    {
                        foreach (
                            var (key, value)
                            in pairs
                        )
                            continue;

                        await foreach (
                            (var id, _)
                            in rows
                        )
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachVariableStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 24
        )
    ]
    public Task No_diagnostic_for_unavoidable_part_width_in_expanded_header() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(24)
            .VerifyAsync(
                """
                class C
                {
                    (int, int)[] p;

                    void M()
                    {
                        foreach (
                            var (key, value)
                            in p
                        )
                            continue;
                    }
                }
                """
            );
}
