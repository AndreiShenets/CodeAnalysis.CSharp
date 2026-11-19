using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.JoinClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_inline_chopped_and_fully_separated_joins() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var inline =
                        from item in items
                        join match in items on item equals match into matches
                        select matches;

                    var chopped =
                        from item in items
                        join match in items
                            on item equals match
                        into matches
                        select matches;

                    var separated =
                        from item in items
                        join match
                            in items
                            on item
                                equals match
                        into matches
                        select matches;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_authored_break_before_into_puts_on_and_into_on_own_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var grouped =
                        from item in items
                        ↓join match in items on item equals match
                            into matches↑
                        select matches;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var grouped =
                        from item in items
                        join match in items
                            on item equals match
                        into matches
                        select matches;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_separated_parts_use_clause_baseline_plus_one_equals_on_line_plus_one_and_into_join_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var grouped =
                        from item in items
                        ↓join match
                                in items

                        on item
                            equals match
                                    into matches↑
                        select matches;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var grouped =
                        from item in items
                        join match
                            in items
                            on item
                                equals match
                        into matches
                        select matches;
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(JoinClauseSyntax),
        typeof(QueryBodySyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_source_moves_in_part_and_source_below_in_and_puts_on_on_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(string text)
                {
                    var matches =
                        from character in text
                        ↓join other in @"first
            second" on character equals other↑
                        select other;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(string text)
                {
                    var matches =
                        from character in text
                        join other
                            in
                                @"first
            second"
                            on character equals other
                        select other;
                }
            }
            """
        );
}
