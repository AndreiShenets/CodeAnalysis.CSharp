using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Subpattern;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(SubpatternSyntax),
            typeof(PropertyPatternClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_extended_multiline_on_colon_line_and_guarded_patterns() =>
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
                        { A: 1 } => "one",
                        { Inner.A: 2 } => "extended",

                        {
                            A: // keep
                                3,
                            Inner: {
                                A: 4,
                                Inner: null
                            }
                        }
                            => "guarded and multiline on colon line",

                        _ => "other"
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(SubpatternSyntax),
            typeof(PropertyPatternClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_name_and_expression_colons() =>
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
    [
        TestArea(
            typeof(SubpatternSyntax),
            typeof(PropertyPatternClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_break_after_colon_joins_pattern_and_removes_gaps() =>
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
                            ↓A:

                    1↑,
                            ↓Inner:
                                { A: 2 }↑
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
                            A: 1,
                            Inner: { A: 2 }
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
            typeof(SubpatternSyntax),
            typeof(PropertyPatternClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_after_name_and_expression_colons() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is { ↓A: 	1↑, ↓Inner.A:  2↑ };
            }
            """,
            """
            record P(int A, P Inner);

            class C
            {
                bool M(P p) => p is { A: 1, Inner.A: 2 };
            }
            """
        );
}
