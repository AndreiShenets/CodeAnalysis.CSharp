using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ForEachStatement;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Multiple,
            MaxLineLength = 40
        )
    ]
    public Task No_diagnostic_for_sync_and_async_headers_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    int[] valuesList;
                    IAsyncEnumerable<int> rows;

                    async Task M()
                    {
                        foreach (var item in valuesList)
                            continue;

                        await foreach (var item in rows)
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 39
        )
    ]
    public Task Fix_headers_one_above_limit_expand_without_moving_foreach_below_await() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(39)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    int[] valuesList;
                    IAsyncEnumerable<int> rows;

                    async Task M()
                    {
                        ↓foreach (var item in valuesList)
                            continue;↑

                        ↓await foreach (var item in rows)
                            continue;↑
                    }
                }
                """,
                """
                using System.Collections.Generic;
                using System.Threading.Tasks;

                class C
                {
                    int[] valuesList;
                    IAsyncEnumerable<int> rows;

                    async Task M()
                    {
                        foreach (
                            var item
                            in valuesList
                        )
                            continue;

                        await foreach (
                            var item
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
            typeof(ForEachStatementSyntax),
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
                    int[] p;

                    void M()
                    {
                        foreach (
                            var itemWithALongName
                            in p
                        )
                            continue;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ForEachStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 60
        )
    ]
    public Task Fix_overwidth_foreach_places_expression_arguments_relative_to_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class Wrapper : List<int>
                {
                    public Wrapper(
                        int[] values,
                        int firstArgumentName,
                        int secondArgumentName
                    )
                    { }
                }

                class C
                {
                    void M(int[] values)
                    {
                        ↓foreach (int item in new Wrapper(values, firstArgumentName: 0, secondArgumentName: 1))
                            ;↑
                    }
                }
                """,
                """
                using System.Collections.Generic;

                class Wrapper : List<int>
                {
                    public Wrapper(
                        int[] values,
                        int firstArgumentName,
                        int secondArgumentName
                    )
                    { }
                }

                class C
                {
                    void M(int[] values)
                    {
                        foreach (
                            int item
                            in new Wrapper(
                                values,
                                firstArgumentName: 0,
                                secondArgumentName: 1
                            )
                        )
                            ;
                    }
                }
                """
            );
}
