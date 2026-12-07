using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_named_nested_and_canonical_multiline_tuples() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (int, long) compact;

                (int, long) spaced;

                (int First, long Second) named;

                ((int, int), long) nested;

                (
                    int First,
                    long Second
                ) chopped;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_tuple_chops_elements_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓(int First,

                    long Second
                , string Third

                )↑ values;
            }
            """,
            """
            class C
            {
                (
                    int First,
                    long Second,
                    string Third
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
        )
    ]
    public Task Fix_owned_comment_boundaries_keep_opener_comment_guarded_comma_and_closer_comment_at_element_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓(/* opener */
            int // first
                    , long
                // last
                    )↑ values;
            }
            """,
            """
            class C
            {
                (/* opener */
                    int // first
                    ,
                    long
                    // last
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_element_chops_tuple_and_moves_only_the_element_start() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓(System.Tuple<
                    int
                >, long)↑ values;
            }
            """,
            """
            class C
            {
                (
                    System.Tuple<
                        int
                    >,
                    long
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_after_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓(int,long)↑ value;
            }
            """,
            """
            class C
            {
                (int, long) value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(FieldDeclarationSyntax),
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
            class C
            {
                ↓( int ,  long	)↑ value;
            }
            """,
            """
            class C
            {
                (int, long) value;
            }
            """
        );
}
