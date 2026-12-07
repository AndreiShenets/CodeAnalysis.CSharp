using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.JoinIntoClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(JoinIntoClauseSyntax),
            typeof(JoinClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_separated_identifier() =>
        StructuralHonestyAnalyzer.VerifyAsync(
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
                        into
                            matches
                        select matches;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(JoinIntoClauseSyntax),
            typeof(JoinClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_identifier_uses_into_line_baseline_plus_one_and_removes_gap() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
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
                        ↓into

                        matches↑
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
                        into
                            matches
                        select matches;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(JoinIntoClauseSyntax),
            typeof(JoinClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_between_into_and_identifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        join match in items
                            on item equals match
                        ↓into@matches↑
                        select @matches;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        join match in items
                            on item equals match
                        into @matches
                        select @matches;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(JoinIntoClauseSyntax),
            typeof(JoinClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_into_and_identifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        join match in items
                            on item equals match
                        ↓into	  @matches↑
                        select @matches;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        join match in items
                            on item equals match
                        into @matches
                        select @matches;
                }
            }
            """
        );
}
