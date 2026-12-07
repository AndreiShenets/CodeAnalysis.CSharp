using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingStatement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_resource_forms_chopped_bodies_and_separated_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable a, IDisposable b, IAsyncDisposable c)
                {
                    using (a)
                        a.Dispose();

                    using (var x = a)
                    { }

                    using (IDisposable x = a)
                    {
                        x.Dispose();
                    }

                    await using (c)
                        ;

                    await using (var x = c)
                    {
                    }

                    using (
                        a
                    )
                        a.Dispose();

                    using (
                        IDisposable x = a,
                            y = b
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
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_single_line_using_always_chops_embedded_empty_and_braced_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable a, IAsyncDisposable c)
                {
                    ↓using (a) a.Dispose();↑

                    ↓using (var x = a) ;↑

                    ↓await using (c) { }↑
                }
            }
            """,
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable a, IAsyncDisposable c)
                {
                    using (a)
                        a.Dispose();

                    using (var x = a)
                        ;

                    await using (c)
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_attached_braces_move_below_header_at_using_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    ↓using (var x = a) {
                        x.Dispose();
                    }↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    using (var x = a)
                    {
                        x.Dispose();
                    }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_starts_remove_gaps_and_use_using_relative_baselines_around_comments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    ↓using (a)


                        // Body.

                        {
                        a.Dispose();
                    }↑

                    ↓using (a)

                    a.Dispose();↑

                    ↓using (a) // Guard.
                            a.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    using (a)
                    // Body.
                    {
                        a.Dispose();
                    }

                    using (a)
                        a.Dispose();

                    using (a) // Guard.
                        a.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(UsingStatementSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_stacked_using_bodies_at_outer_baseline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    using (a)
                    using (b)
                    {
                        a.Dispose();
                    }

                    using (var x = a)
                    using (var y = b)
                    using (b)
                        x.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(UsingStatementSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_stacked_using_body_starts_at_outer_baseline_without_gaps_after_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    ↓using (a) using (b)
                    {
                        a.Dispose();
                    }↑

                    ↓using (a)

                        // Inner.
                        using (b)
                            a.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    using (a)
                    using (b)
                    {
                        a.Dispose();
                    }

                    using (a)
                    // Inner.
                    using (b)
                        a.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_keyword_paren_break_joins_but_comment_indents_guarded_paren_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    ↓using

            (a)
                        a.Dispose();↑

                    ↓using // keep
                    (a)
                        a.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    using (a)
                        a.Dispose();

                    using // keep
                        (a)
                        a.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_whitespace_only_await_using_break_joins_but_comment_indents_guarded_using_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IAsyncDisposable c)
                {
                    ↓await
                        using (c)
                        return;↑

                    ↓await // keep
                    using (c
                        ) return;↑
                }
            }
            """,
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IAsyncDisposable c)
                {
                    await using (c)
                        return;

                    await // keep
                        using (
                            c
                        )
                        return;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_open_paren_with_multiline_resource_separates_resource_and_close_paren() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    ↓using // keep
                        (a
                            ?? b)
                        a.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    using // keep
                        (
                            a
                            ?? b
                        )
                        a.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_authored_parenthesis_breaks_use_resource_and_using_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    ↓using (
                            var x = a
                                )
                        x.Dispose();↑

                    ↓using (var x = a
                    )
                        x.Dispose();↑

                    ↓using (
                        var x = a)
                        x.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a)
                {
                    using (
                        var x = a
                    )
                        x.Dispose();

                    using (
                        var x = a
                    )
                        x.Dispose();

                    using (
                        var x = a
                    )
                        x.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_expression_or_declaration_starts_after_open_paren_and_closes_at_using_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    ↓using (a
                        ?? b)
                        a.Dispose();↑

                    ↓using (IDisposable x = a,
                        y = b)
                        x.Dispose();↑
                }
            }
            """,
            """
            using System;

            class C
            {
                void M(IDisposable a, IDisposable b)
                {
                    using (
                        a
                        ?? b
                    )
                        a.Dispose();

                    using (
                        IDisposable x = a,
                            y = b
                    )
                        x.Dispose();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_before_resource_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable resource, IAsyncDisposable asyncResource)
                {
                    ↓using(resource)
                        ;↑

                    ↓await using(var value = asyncResource)
                        ;↑
                }
            }
            """,
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable resource, IAsyncDisposable asyncResource)
                {
                    using (resource)
                        ;

                    await using (var value = asyncResource)
                        ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_keywords_and_resource_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable resource, IAsyncDisposable asyncResource)
                {
                    ↓using  ( resource	)
                        ;↑

                    ↓await	 using  ( var value = asyncResource  )
                        ;↑
                }
            }
            """,
            """
            using System;
            using System.Threading.Tasks;

            class C
            {
                async Task M(IDisposable resource, IAsyncDisposable asyncResource)
                {
                    using (resource)
                        ;

                    await using (var value = asyncResource)
                        ;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiple_declarators_take_continuation_baseline_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(System.IDisposable x, System.IDisposable y)
                {
                    ↓using (System.IDisposable d = x, e = y) { }↑
                }
            }
            """,
            """
            class C
            {
                void M(System.IDisposable x, System.IDisposable y)
                {
                    using (
                        System.IDisposable d = x,
                            e = y
                    )
                    { }
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 42,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_header_expansion_places_declaration_value_one_level_in_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(42)
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        ↓using // guard
                            (System.IO.Stream s = System.IO.Stream.Null) s.Flush();↑
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        using // guard
                            (
                                System.IO.Stream s =
                                    System.IO.Stream.Null
                            )
                            s.Flush();
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingStatementSyntax),
            typeof(BlockSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_expression_break_keeps_parentheses_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string s = "";

                System.IDisposable Get(int x) => null!;

                void M()
                {
                    using (Get(↓s.
                        Length↑))
                    { }
                }
            }
            """,
            """
            class C
            {
                string s = "";

                System.IDisposable Get(int x) => null!;

                void M()
                {
                    using (Get(s.Length))
                    { }
                }
            }
            """
        );
}
