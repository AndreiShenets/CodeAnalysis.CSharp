using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_empty_short_and_canonical_multiline_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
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
                        { A: 0 } => "compact",
                        { A: 1, B: 2 } => "pair",
                        { A: 2, B: 3, C: 4, D: 5 } => "four short entries",

                        {
                            A: 3,
                            B: 4
                        }
                            => "chopped",

                        {
                            A: 5,
                            B: 6,
                        }
                            => "trailing comma",

                        { } => "empty",
                        null => "null"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_clause_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public int B;
                public int C;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        ↓{ A: 1,

                            B: 2
                        , C: 3 }↑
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
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            A: 1,
                            B: 2,
                            C: 3
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_comma_is_kept_and_closer_comment_uses_entry_level() =>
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
                        ↓{
                            A: 1,
                            B: 2,
                        // last
                        }↑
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
                            A: 1,
                            B: 2,
                            // last
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(RecursivePatternSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is ↓{ 	A: 1  ,  Inner: null ,  }↑ or ↓{  A: 2 	}↑ or ↓{ 	 }↑;
            }
            """,
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is { A: 1, Inner: null, } or { A: 2 } or { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(RecursivePatternSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is ↓{A: 1,Inner: null,}↑ or ↓{A: 2}↑ or ↓{}↑;
            }
            """,
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is { A: 1, Inner: null, } or { A: 2 } or { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PropertyPatternClauseSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_subpattern_break_keeps_clause_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                R r = new(1, 2);

                void Use(bool x) { }

                record R(int A, int B);

                void M()
                {
                    Use(r is { A: ↓-
                        1↑ });
                }
            }
            """,
            """
            class C
            {
                R r = new(1, 2);

                void Use(bool x) { }

                record R(int A, int B);

                void M()
                {
                    Use(r is { A: -1 });
                }
            }
            """
        );
}
