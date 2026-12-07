using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LetClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(LetClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_trailing_and_leading_equals_layouts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        let inline = item * 2
                        let trailing =
                            item * 3
                        let leading
                            = item * 4
                        select inline + trailing + leading;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LetClauseSyntax),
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
    public Task Fix_multiline_value_moves_below_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        ↓let text = @"first
            second"↑
                        select text + item;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        let text =
                            @"first
            second"
                        select text + item;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LetClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_lone_equals_joins_name_and_value_uses_clause_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        ↓let doubled
                            =
                                item * 2↑
                        select doubled;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var values =
                        from item in items
                        let doubled =
                            item * 2
                        select doubled;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LetClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_around_the_identifier_and_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        ↓let@copy=item↑
                        select @copy;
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
                        let @copy = item
                        select @copy;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(LetClauseSyntax),
            typeof(QueryBodySyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_around_the_identifier_and_equals() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    var query =
                        from item in items
                        ↓let	 @copy  =  item↑
                        select @copy;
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
                        let @copy = item
                        select @copy;
                }
            }
            """
        );
}
