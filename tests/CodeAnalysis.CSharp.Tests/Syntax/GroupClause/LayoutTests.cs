using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GroupClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_compact_anonymous_and_separated_by_parts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var inline =
                        from item in items
                        group item by item % 2;

                    var compactKey =
                        from item in items
                        group item by new { Value = item, Doubled = item * 2 };

                    var separated =
                        from item in items
                        group item
                            by item % 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_by_part_uses_clause_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        ↓group item

                        by item % 2↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item
                            by item % 2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_key_moves_by_part_and_key_below_by() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        ↓group item by @"first
            second"↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item
                            by
                                @"first
            second";
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_anonymous_object_key_moves_below_by() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        ↓group item by new
                        {
                            Value = item,
                            Doubled = item * 2
                        }↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var groups =
                        from item in items
                        group item
                            by
                                new
                                {
                                    Value = item,
                                    Doubled = item * 2
                                };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_element_by_keyword_and_key() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from value in values
                        ↓group(value)by(value % 2)↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from value in values
                        group (value) by (value % 2);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GroupClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_element_by_keyword_and_key() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from value in values
                        ↓group  	 (value)  by  (value % 2)↑;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] values)
                {
                    var query =
                        from value in values
                        group (value) by (value % 2);
                }
            }
            """
        );
}
