using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task No_diagnostic_for_chopped_arms_preserved_grouping_trailing_commas_and_compact_empty_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                static int Create(int a) => a;

                string Grouped(int x) =>
                    x switch
                    {
                        1 => "a",
                        2 => "b",

                        3 => "c",


                        _ => "d",
                    };

                string MultilineArm(int x) =>
                    x switch
                    {
                        > 0
                        and < 99
                            => "a",

                        _ => "b"
                    };

                string Empty(int x) => x switch { };

                string MultilineGoverning(int x) =>
                    Create(
                        x
                    )
                        switch
                    {
                        _ => "a"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_compact_body_always_chops_with_braces_at_baseline_keeping_trailing_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string Compact(int x) =>
                    ↓x switch { 1 => "a", _ => "b" }↑;

                string TrailingComma(int x) =>
                    ↓x switch { _ => "a", }↑;
            }
            """,
            """
            class C
            {
                string Compact(int x) =>
                    x switch
                    {
                        1 => "a",
                        _ => "b"
                    };

                string TrailingComma(int x) =>
                    x switch
                    {
                        _ => "a",
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_inline_opener_misplaced_arms_and_closer_use_baselines_without_brace_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string Inline(int x) =>
                    ↓x switch {
                    1 => "a",
                            _ => "b"
                        }↑;

                string Separated(int x) =>
                    ↓x switch

                        {

                        1 => "a",
                        _ => "b"

                    }↑;

                string Keyword(int x) =>
                    ↓x
                        switch
                        {
                        1 => "a",
                        _ => "b"
                    }↑;

                int EmptyKeyword(int x) =>
                    ↓x
                        switch
                        {

                    }↑;
            }
            """,
            """
            class C
            {
                string Inline(int x) =>
                    x switch
                    {
                        1 => "a",
                        _ => "b"
                    };

                string Separated(int x) =>
                    x switch
                    {
                        1 => "a",
                        _ => "b"
                    };

                string Keyword(int x) =>
                    x
                        switch
                    {
                        1 => "a",
                        _ => "b"
                    };

                int EmptyKeyword(int x) =>
                    x
                        switch
                    {
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Separated commas"
    )]
    public Task Fix_separated_commas_join_their_arm_and_following_arms_start_own_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    ↓x switch
                    {
                        1 => "a"
                        , 2 => "b"

                        ,
                        _ => "c"
                    }↑;
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        1 => "a",
                        2 => "b",
                        _ => "c"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_multiline_arm_requires_blank_lines_while_single_line_arms_stay_grouped() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    ↓x switch
                    {
                        0 => "zero",
                        1 => "one",
                        > 1
                        and < 99
                            => "small",
                        _ => "other"
                    }↑;
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        0 => "zero",
                        1 => "one",

                        > 1
                        and < 99
                            => "small",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Multiline governing expression"
    )]
    public Task Fix_multiline_governing_expression_moves_switch_and_braces_to_own_lines_one_level_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int Create(int a) => a;

                string Body(int x) =>
                    ↓Create(
                        x
                    ) switch {
                        _ => "a"
                    }↑;

                string Empty(int x) =>
                    ↓Create(
                        x
                    ) switch { }↑;
            }
            """,
            """
            class C
            {
                static int Create(int a) => a;

                string Body(int x) =>
                    Create(
                        x
                    )
                        switch
                    {
                        _ => "a"
                    };

                string Empty(int x) =>
                    Create(
                        x
                    )
                        switch
                    { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Multiline governing expression",
        DotnetFormatCompatibility = false
    )]
    public Task
        Fix_multiline_governing_expression_indents_braces_under_switch_when_dotnet_format_compatibility_is_disabled() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithDotnetFormatCompatibility(false)
                .VerifyAsync(
                    """
                    class C
                    {
                        static int Create(int a) => a;

                        string Body(int x) =>
                            ↓Create(
                                x
                            ) switch {
                                _ => "a"
                            }↑;

                        string Empty(int x) =>
                            ↓Create(
                                x
                            ) switch { }↑;
                    }
                    """,
                    """
                    class C
                    {
                        static int Create(int a) => a;

                        string Body(int x) =>
                            Create(
                                x
                            )
                                switch
                                {
                                    _ => "a"
                                };

                        string Empty(int x) =>
                            Create(
                                x
                            )
                                switch
                                { };
                    }
                    """
                );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_standalone_comments_use_arm_level_including_before_closer_and_opener_comment_stays() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    ↓x switch
                    { // open
                    // first
                        1 => "a",
                                // last
                        _ => "b"
                // end
                    }↑;
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    { // open
                        // first
                        1 => "a",
                        // last
                        _ => "b"
                        // end
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_at_switch_keyword_empty_braces_and_arm_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Empty(int x) => ↓(x) 	switch  {  }↑;

                int M(int x) =>
                    ↓x 	switch
                    {
                        _ => 1 	,
                    }↑;
            }
            """,
            """
            class C
            {
                int Empty(int x) => (x) switch { };

                int M(int x) =>
                    x switch
                    {
                        _ => 1,
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_missing_whitespace_at_switch_keyword_and_empty_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int Empty(int x) => ↓(x)switch{}↑;
            }
            """,
            """
            class C
            {
                int Empty(int x) => (x) switch { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_comment_in_empty_switch_expression_at_arm_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        // empty
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SwitchExpressionSyntax),
        typeof(ArrowExpressionClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_joinable_unary_break_adds_no_blank_line_between_arms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        ↓-
                            2↑ => 1,
                        _ => 0
                    };
            }
            """,
            """
            class C
            {
                int M(int x) =>
                    x switch
                    {
                        -2 => 1,
                        _ => 0
                    };
            }
            """
        );
}
