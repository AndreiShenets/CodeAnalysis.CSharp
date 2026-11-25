using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingStatement;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(UsingStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.At,
        Items = ItemCount.Multiple,
        MaxLineLength = 37
    )]
    public Task No_diagnostic_for_sync_and_async_headers_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                using System;
                using System.Threading.Tasks;

                class C
                {
                    IDisposable disposable;
                    IAsyncDisposable rows;

                    async Task M()
                    {
                        using (var item = disposable)
                            return;

                        await using (var item = rows)
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(UsingStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        Items = ItemCount.Multiple,
        MaxLineLength = 36
    )]
    public Task Fix_headers_one_above_limit_break_after_open_paren_without_moving_using_below_await() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                using System;
                using System.Threading.Tasks;

                class C
                {
                    IDisposable disposable;
                    IAsyncDisposable rows;

                    async Task M()
                    {
                        ↓using (var item = disposable)
                            return;↑

                        ↓await using (var item = rows)
                            return;↑
                    }
                }
                """,
                """
                using System;
                using System.Threading.Tasks;

                class C
                {
                    IDisposable disposable;
                    IAsyncDisposable rows;

                    async Task M()
                    {
                        using (
                            var item = disposable
                        )
                            return;

                        await using (
                            var item = rows
                        )
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(UsingStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Items = ItemCount.Single,
        MaxLineLength = 26
    )]
    public Task No_diagnostic_for_unavoidable_resource_width_after_break() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(26)
            .VerifyAsync(
                """
                using System;

                class C
                {
                    void M(IDisposable dd)
                    {
                        using (
                            (((((((dd)))))))
                        )
                            return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(UsingStatementSyntax),
        typeof(BlockSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 35,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Guarded await keyword"
    )]
    public Task Fix_overwidth_guarded_await_using_expands_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                using System;
                using System.Threading.Tasks;

                class C
                {
                    async Task M(
                        IAsyncDisposable
                            resourceWithVeryLongName
                    )
                    {
                        ↓await // keep
                            using (resourceWithVeryLongName)
                            return;↑
                    }
                }
                """,
                """
                using System;
                using System.Threading.Tasks;

                class C
                {
                    async Task M(
                        IAsyncDisposable
                            resourceWithVeryLongName
                    )
                    {
                        await // keep
                            using (
                                resourceWithVeryLongName
                            )
                            return;
                    }
                }
                """
            );
}
