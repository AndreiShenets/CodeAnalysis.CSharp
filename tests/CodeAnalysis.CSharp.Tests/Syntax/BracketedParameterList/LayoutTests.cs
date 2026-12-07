using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedParameterList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_authored_multiline_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public int this[int first, long second] => 0;

                public int this[
                    string first,
                    long second
                ]
                    => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_multiline_list_chops_entries_trims_owned_gaps_and_joins_leading_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int this↓[int first,

            long second

                    , string third

                        ]↑
                    => 0;
            }
            """,
            """
            class C
            {
                public int this[
                    int first,
                    long second,
                    string third
                ]
                    => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_owned_comment_boundaries_keep_guarded_comma_and_indent_closer_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int this↓[ // keys
            int first /* first */
                , long second

                    // closer
                        ]↑
                    => 0;
            }
            """,
            """
            class C
            {
                public int this[ // keys
                    int first /* first */
                    ,
                    long second
                    // closer
                ]
                    => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_brackets_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int this↓[int x,int y]↑ => 0;
            }
            """,
            """
            class C
            {
                int this[int x, int y] => 0;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BracketedParameterListSyntax),
            typeof(IndexerDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_brackets_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int this↓[	int x ,  int y ]↑ => 0;
            }
            """,
            """
            class C
            {
                int this[int x, int y] => 0;
            }
            """
        );
}
