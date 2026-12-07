using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_rank_continues_an_already_continued_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public
                    int // result type
            [] M()
                {
                    return null;
                }↑
            }
            """,
            """
            class C
            {
                public
                    int // result type
                        []
                    M()
                {
                    return null;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(ParameterSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_parameter_type_rank_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(↓int
                    [,]↑ values)
                {
                }
            }
            """,
            """
            class C
            {
                void M(int[,] values)
                {
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(TypeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_type_argument_ranks_join_or_continue_the_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    ↓int
                        []↑,
                    ↓long // keep
            [,]↑
                > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int[],
                    long // keep
                        [,]
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_ranks_join_through_otherwise_unformatted_typeof() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Type M()
                {
                    return typeof(↓int
                        []
                        [,]↑);
                }
            }
            """,
            """
            class C
            {
                System.Type M()
                {
                    return typeof(int[][,]);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(ArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_creation_type_ranks_keep_creation_owned_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[][] joined =
                    new ↓int
                        [2]
                    []↑;

                int[] guarded =
                    new // type
                        ↓int // rank
                [3]↑;
            }
            """,
            """
            class C
            {
                int[][] joined =
                    new int[2][];

                int[] guarded =
                    new // type
                        int // rank
                            [3];
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayTypeSyntax),
            typeof(StackAllocArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_stackalloc_type_rank_joins() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> values =
                        stackalloc ↓int
                            [3]↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> values =
                        stackalloc int[3];
                }
            }
            """
        );
}
