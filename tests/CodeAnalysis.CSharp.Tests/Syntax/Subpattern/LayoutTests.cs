using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Subpattern;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_extended_separated_and_multiline_patterns_below_colon() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class P
            {
                public int A;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        { A: 0 } => "named",
                        { A :  1 } => "spaced",
                        { Inner.A: 2 } => "extended",

                        {
                            A:
                                3,
                            Inner:
                                {
                                    A: 4,
                                    Inner: null
                                }
                        }
                            => "separated and multiline",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_name_and_expression_colons_get_one_space_before_pattern() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        { ↓A:1↑, ↓Inner.A:2↑ } => "a",
                        _ => "b"
                    };
            }
            """,
            """
            class P
            {
                public int A;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        { A: 1, Inner.A: 2 } => "a",
                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_pattern_uses_subpattern_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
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
                            ↓A:

                    1↑,
                            B: 2
                        }
                            => "a",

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
                            A:
                                1,
                            B: 2
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Inline multiline pattern"
    )]
    public Task Fix_inline_multiline_pattern_moves_below_colon_at_subpattern_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            ↓Inner: {
                                A: 1,
                                Inner: null
                            }↑,
                            A: 2
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class P
            {
                public int A;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            Inner:
                                {
                                    A: 1,
                                    Inner: null
                                },
                            A: 2
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_pattern_moves_below_colon_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            ↓Inner: { A: 100000000, B: 200000000, C: 300000000, D: 40 }↑,
                            A: 1
                        }
                            => "a",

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
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            Inner:
                                {
                                    A: 100000000,
                                    B: 200000000,
                                    C: 300000000,
                                    D: 40
                                },
                            A: 1
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );
}
