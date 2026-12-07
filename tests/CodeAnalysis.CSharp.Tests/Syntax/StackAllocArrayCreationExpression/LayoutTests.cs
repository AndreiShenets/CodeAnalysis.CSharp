using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.StackAllocArrayCreationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_compact_and_canonical_multiline_initializers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> compact = stackalloc int[] { 1, 2 };

                    System.Span<int> multiline =
                        stackalloc int[]
                        {
                            1,
                            2
                        };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_initializer_starts_own_line_at_stackalloc_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> trailing =
                        ↓stackalloc int[] {
                            1
                        }↑;

                    System.Span<int> separated =
                        ↓stackalloc int[]

                            {
                            1
                        }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> trailing =
                        stackalloc int[]
                        {
                            1
                        };

                    System.Span<int> separated =
                        stackalloc int[]
                        {
                            1
                        };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_predicted_multiline_initializer_starts_own_line_at_stackalloc_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> values =
                        ↓stackalloc int[] { 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> values =
                        stackalloc int[]
                        {
                            10000,
                            20000,
                            30000,
                            40000,
                            50000,
                            60000,
                            70000
                        };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_omitted_initializer_pointer_and_guarded_type() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M(int n)
                    {
                        System.Span<int> span = stackalloc int[n];

                        int* pointer = stackalloc int[3];

                        System.Span<int> guarded =
                            stackalloc // keep
                                int[3];

                        int* guardedInitializer =
                            stackalloc // keep
                                int[]
                            { };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "stackalloc / type join"
        )
    ]
    public Task Fix_whitespace_only_stackalloc_type_break_joins_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M()
                    {
                        int* pointer =
                            ↓stackalloc

                                int[3]↑;

                        System.Span<int> initializer =
                            ↓stackalloc
                            int[] { 1 }↑;
                    }
                }
                """,
                """
                unsafe class C
                {
                    void M()
                    {
                        int* pointer =
                            stackalloc int[3];

                        System.Span<int> initializer =
                            stackalloc int[] { 1 };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_type_stays_at_stackalloc_continuation_and_moves_initializer_below() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> sized =
                        ↓stackalloc // keep
                        int[3]↑;

                    System.Span<int> initializer =
                        ↓stackalloc // keep

                                int[] { }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> sized =
                        stackalloc // keep
                            int[3];

                    System.Span<int> initializer =
                        stackalloc // keep
                            int[]
                        { };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_around_array_type_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> a = ↓stackalloc 	int[2]↑;
                    System.Span<int> b = ↓stackalloc 	int[]  { 1, 2 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> a = stackalloc int[2];
                    System.Span<int> b = stackalloc int[] { 1, 2 };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_around_array_type_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<(int, int)> b = ↓stackalloc(int, int)[]{ (1, 2) }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<(int, int)> b = stackalloc (int, int)[] { (1, 2) };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(StackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_rank_break_keeps_compact_initializer_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> b = stackalloc ↓int
                            []↑ { 1, 2 };
                    }
                }
                """,
                """
                class C
                {
                    void M()
                    {
                        System.Span<int> b = stackalloc int[] { 1, 2 };
                    }
                }
                """
            );
}
