using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitStackAllocArrayCreationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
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
                    System.Span<int> compact = stackalloc[] { 1, 2 };

                    System.Span<int> multiline =
                        stackalloc[]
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
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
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
                        ↓stackalloc[] {
                            1
                        }↑;

                    System.Span<int> separated =
                        ↓stackalloc[]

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
                        stackalloc[]
                        {
                            1
                        };

                    System.Span<int> separated =
                        stackalloc[]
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
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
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
                        ↓stackalloc[] { 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> values =
                        stackalloc[]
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
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_pointer_and_guarded_brackets() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M()
                    {
                        int* pointer = stackalloc[] { 1 };

                        System.Span<int> spaced = stackalloc[] { 1 };

                        System.Span<int> guardedOpener =
                            stackalloc // keep
                                []
                            {
                                1
                            };

                        System.Span<int> guardedCloser =
                            stackalloc[ // keep
                            ]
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
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "stackalloc and bracket joins"
        )
    ]
    public Task Fix_whitespace_only_stackalloc_and_bracket_breaks_join_with_no_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    void M()
                    {
                        int* opener =
                            ↓stackalloc
                                [] { 1 }↑;

                        System.Span<int> closer =
                            ↓stackalloc[

                            ] { 1 }↑;
                    }
                }
                """,
                """
                unsafe class C
                {
                    void M()
                    {
                        int* opener =
                            stackalloc[] { 1 };

                        System.Span<int> closer =
                            stackalloc[] { 1 };
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_bracket_breaks_keep_tokens_at_stackalloc_relative_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> opener =
                        ↓stackalloc // keep
                        []
                        {
                            1
                        }↑;

                    System.Span<int> closer =
                        ↓stackalloc[ // keep
                            ]
                        {
                            1
                        }↑;

                    System.Span<int> comment =
                        ↓stackalloc[
                        // keep
                        ]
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
                    System.Span<int> opener =
                        stackalloc // keep
                            []
                        {
                            1
                        };

                    System.Span<int> closer =
                        stackalloc[ // keep
                        ]
                        {
                            1
                        };

                    System.Span<int> comment =
                        stackalloc[
                            // keep
                        ]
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
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_at_brackets_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> values = ↓stackalloc[]{ 1 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> values = stackalloc[] { 1 };
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ImplicitStackAllocArrayCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_brackets_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Span<int> values = ↓stackalloc  	 [  ]  { 1 }↑;
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Span<int> values = stackalloc[] { 1 };
                }
            }
            """
        );
}
