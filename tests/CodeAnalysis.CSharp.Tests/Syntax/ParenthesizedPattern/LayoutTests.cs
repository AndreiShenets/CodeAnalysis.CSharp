using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ParenthesizedPattern;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_parentheses_and_canonical_multiline_parentheses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                bool Compact(int x) => x is (> 0 and < 10);
                bool Spaced(int x) => x is (> 0);
                bool Nested(int x) => x is ((> 0));

                bool Authored(int x) =>
                    x
                        is (
                            > 0 and < 10
                        );

                bool Canonical(int x) =>
                    x
                        is (
                            > 0
                            and < 10
                            and not 3
                            and not 7
                        );
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_content_starts_after_open_paren_and_close_paren_uses_parentheses_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int value)
                {
                    return value
                        is ↓(> 0
                            and < 10
                            and not 3
                            and not 7)↑;
                }
            }
            """,
            """
            class C
            {
                bool M(int value)
                {
                    return value
                        is (
                            > 0
                            and < 10
                            and not 3
                            and not 7
                        );
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(UnaryPatternSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_content_predicted_multiline_expands_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        not ↓(> 0 and < 10 and not 3 and not 7)↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class C
            {
                string M(int x) =>
                    x switch
                    {
                        not (
                            > 0
                            and < 10
                            and not 3
                            and not 7
                        )
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_break_at_either_boundary_takes_canonical_shape_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool First(int x) =>
                    x
                        is ↓(

                                > 0 and < 10)↑;

                bool Second(int x) =>
                    x
                        is ↓(> 0 and < 10

                                )↑;
            }
            """,
            """
            class C
            {
                bool First(int x) =>
                    x
                        is (
                            > 0 and < 10
                        );

                bool Second(int x) =>
                    x
                        is (
                            > 0 and < 10
                        );
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_excess_whitespace_inside_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                bool M(int x) => x is ↓( > 0	)↑;
            }
            """,
            """
            class C
            {
                bool M(int x) => x is (> 0);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParenthesizedPatternSyntax),
        typeof(IsPatternExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_bare_multiline_property_pattern_aligns_with_open_paren_in_compat_mode() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Target
            {
                public int A;
                public int B;
            }

            class C
            {
                bool M(Target t) =>
                    t is ↓(
                        {
                            A: 1,
                            B: 2
                        }
                    )↑;
            }
            """,
            """
            class Target
            {
                public int A;
                public int B;
            }

            class C
            {
                bool M(Target t) =>
                    t is (
                    {
                        A: 1,
                        B: 2
                    }
                    );
            }
            """
        );
}
