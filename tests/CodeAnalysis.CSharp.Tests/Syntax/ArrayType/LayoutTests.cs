using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_attached_guarded_and_multiline_element_ranks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] attached;

                System.Tuple<int>[][,] jagged;

                int // keep
                    [] guarded;

                int[] // first
                    [] // second
                    [,] successive;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                >[] multilineElement;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_rank_breaks_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int
                    []↑ first;

                ↓System.Tuple<int>
                []

                [,]↑ second;

                ↓System.Collections.Generic.Dictionary<
                    int,
                    long
                >
                    []↑ third;
            }
            """,
            """
            class C
            {
                int[] first;

                System.Tuple<int>[][,] second;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                >[] third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_ranks_use_type_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int // keep
                []↑ first;

                ↓int // first

                        [] // second
                [,]↑ second;

                ↓System.Collections.Generic.Dictionary<
                    int,
                    long
                > // keep
                            []↑ third;
            }
            """,
            """
            class C
            {
                int // keep
                    [] first;

                int // first
                    [] // second
                    [,] second;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                > // keep
                    [] third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_before_first_and_successive_ranks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int	[]  [,]↑ values;
            }
            """,
            """
            class C
            {
                int[][,] values;
            }
            """
        );
}
