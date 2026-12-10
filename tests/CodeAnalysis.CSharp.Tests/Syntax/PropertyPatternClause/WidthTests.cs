using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_fifty_characters_without_count_threshold() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
                public int E;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        { A: 100000000, B: 200000000, C: 300000000, D: 4 } => "fifty",
                        { A: 1, B: 2, C: 3, D: 4, E: 5 } => "five short entries",
                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Below,
        Items = ItemCount.Multiple
    )]
    public Task Fix_fifty_one_characters_expand_below_maximum_width() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        ↓{ A: 100000000, B: 200000000, C: 300000000, D: 40 } => "a"↑,

                        _ => "b"
                    };
            }
            """,
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            A: 100000000,
                            B: 200000000,
                            C: 300000000,
                            D: 40
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 36,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_clause_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                class P
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            { A: 10, B: 20 } => "a",
                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SwitchExpressionArmSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 27,
        Items = ItemCount.Multiple
    )]
    public Task Fix_clause_still_overlong_after_arm_moves_arrow_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(27)
            .VerifyAsync(
                """
                class P
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            ↓{ A: 10, B: 20 } => "a"↑,

                            _ => "b"
                        };
                }
                """,
                """
                class P
                {
                    public int A;
                    public int B;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                A: 10,
                                B: 20
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_joinable_unary_break_in_compact_threshold_places_subpatterns_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    bool M(string s) ↓=> s is { Length: -
                        1000000000 or 2000000000 or 2000000001 }↑;
                }
                """,
                """
                class C
                {
                    bool M(string s) =>
                        s is
                        {
                            Length: -1000000000 or 2000000000 or 2000000001
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 38,
        Items = ItemCount.Single
    )]
    public Task Fix_joinable_nested_subpattern_colon_break_keeps_inner_clause_compact_when_joined_line_fits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                record R(string Note);

                class C
                {
                    bool M(R r) =>
                        ↓r is { Note: { Length
                            : > 0 } }↑;
                }
                """,
                """
                record R(string Note);

                class C
                {
                    bool M(R r) =>
                        r is
                        {
                            Note: { Length: > 0 }
                        };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(IfStatementSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_recursive_pattern_over_fifty_expands_property_clause_first_and_keeps_is_with_narrow_left_part() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class LambdaExpressionSyntax
            {
                public object? ExpressionBody { get; init; }
            }

            class C
            {
                bool M(object node, bool flag)
                {
                    ↓if (node is LambdaExpressionSyntax { ExpressionBody: { } expression } lambda
                        && flag)
                    {
                        return expression is not null;
                    }↑

                    return false;
                }
            }
            """,
            """
            class LambdaExpressionSyntax
            {
                public object? ExpressionBody { get; init; }
            }

            class C
            {
                bool M(object node, bool flag)
                {
                    if (
                        node is LambdaExpressionSyntax
                        {
                            ExpressionBody: { } expression
                        } lambda
                        && flag
                    )
                    {
                        return expression is not null;
                    }

                    return false;
                }
            }
            """
        );
}
