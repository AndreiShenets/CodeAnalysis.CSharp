using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleElement;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_separated_and_multiline_type_elements() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                (int First, long Second) inline;

                (
                    int
                        First,
                    System.Tuple<
                        int
                    >
                        Second
                ) separated;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_name_uses_element_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (
                    ↓int

                    First↑,
                    ↓long // keep
                                Second↑
                ) values;
            }
            """,
            """
            class C
            {
                (
                    int
                        First,
                    long // keep
                        Second
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_type_separates_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (
                    ↓System.Tuple<
                        int
                    > First↑,
                    long Second
                ) values;
            }
            """,
            """
            class C
            {
                (
                    System.Tuple<
                        int
                    >
                        First,
                    long Second
                ) values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_between_type_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (↓int[]First↑, int Second) value;
            }
            """,
            """
            class C
            {
                (int[] First, int Second) value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(TupleTypeSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_between_type_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (↓int[] 	 First↑, int Second) value;
            }
            """,
            """
            class C
            {
                (int[] First, int Second) value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleElementSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_reindented_alias_tuple_keeps_guarded_name_one_level_in_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using ↓Pair
              =↑ ↓(
                int // guard
              First,
                int Second
              )↑;
            """,
            """
            using Pair
                = (
                    int // guard
                        First,
                    int Second
                );
            """
        );
}
