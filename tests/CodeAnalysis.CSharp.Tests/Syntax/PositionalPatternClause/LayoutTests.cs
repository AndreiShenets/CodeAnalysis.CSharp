using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PositionalPatternClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(SwitchExpressionArmSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_named_untyped_and_canonical_multiline_clauses() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                string M(Point point) =>
                    point switch
                    {
                        Point(0, 0) => "origin",
                        Point(1, 1) => "spaced",
                        Point(X: 2, Y: 2) => "named",
                        (3, 3) => "untyped",

                        Point(
                            X: 4,
                            Y: 4
                        )
                            => "chopped",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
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
    public Task Fix_multiline_clause_chops_named_subpatterns_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y, int Z);

            class C
            {
                string M(Point point) =>
                    point switch
                    {
                        Point↓(X: 1,

                            Y: 2
                        , Z: 3)↑
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            record Point(int X, int Y, int Z);

            class C
            {
                string M(Point point) =>
                    point switch
                    {
                        Point(
                            X: 1,
                            Y: 2,
                            Z: 3
                        )
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(RecursivePatternSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                bool M(Point point) => point is Point↓(0,1)↑;
            }
            """,
            """
            record Point(int X, int Y);

            class C
            {
                bool M(Point point) => point is Point(0, 1);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
            typeof(RecursivePatternSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_delimiters_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record Point(int X, int Y);

            class C
            {
                bool M(Point point) => point is Point↓( 0 ,  1	)↑;
            }
            """,
            """
            record Point(int X, int Y);

            class C
            {
                bool M(Point point) => point is Point(0, 1);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PositionalPatternClauseSyntax),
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
                    Use(r is (↓-
                        1↑, 2));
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
                    Use(r is (-1, 2));
                }
            }
            """
        );
}
