#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UnsafeExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(BinaryExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_nested_and_canonical_multiline_unsafe_expressions() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        var compact = unsafe (*a);
                        var nested = unsafe (unsafe (*a));

                        var authored =
                            unsafe (
                                *a || *b
                            );

                        return unsafe (
                            *a
                            || *b
                            || *c
                            || *d
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_content_starts_after_open_paren_and_close_paren_uses_unsafe_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return ↓unsafe (*a
                            || *b
                            || *c
                            || *d)↑;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return unsafe (
                            *a
                            || *b
                            || *c
                            || *d
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_content_predicted_multiline_expands_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return ↓unsafe (*a || *b || *c || *d)↑;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return unsafe (
                            *a
                            || *b
                            || *c
                            || *d
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(UnsafeExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_nested_unsafe_expressions_predicted_multiline_expand_each_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return ↓unsafe (unsafe (*a || *b || *c || *d))↑;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    bool M()
                    {
                        return unsafe (
                            unsafe (
                                *a
                                || *b
                                || *c
                                || *d
                            )
                        );
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_authored_break_at_either_boundary_takes_canonical_shape_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M()
                    {
                        var first =
                            ↓unsafe (

                                    *a || *b)↑;

                        var second =
                            ↓unsafe (*a || *b

                                    )↑;

                        return first && second;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M()
                    {
                        var first =
                            unsafe (
                                *a || *b
                            );

                        var second =
                            unsafe (
                                *a || *b
                            );

                        return first && second;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_keyword_break_joins_open_paren_with_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int* p;

                    int M() =>
                        ↓unsafe

                        (*p)↑;
                }
                """,
                """
                class C
                {
                    int* p;

                    int M() =>
                        unsafe (*p);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_open_paren_uses_unsafe_baseline_plus_one_as_parentheses_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int* p;
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    int M() =>
                        ↓unsafe // why

                        (*p)↑;

                    bool N() =>
                        ↓unsafe // why
                        (*a || *b || *c || *d)↑;
                }
                """,
                """
                class C
                {
                    int* p;
                    bool* a;
                    bool* b;
                    bool* c;
                    bool* d;

                    int M() =>
                        unsafe // why
                            (*p);

                    bool N() =>
                        unsafe // why
                            (
                                *a
                                || *b
                                || *c
                                || *d
                            );
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_trailing_open_paren_comment_stays_and_standalone_close_paren_comment_uses_content_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M()
                    {
                        var value =
                            ↓unsafe ( // why
                            *a || *b
                        // end
                                )↑;

                        return value;
                    }
                }
                """,
                """
                class C
                {
                    bool* a;
                    bool* b;

                    bool M()
                    {
                        var value =
                            unsafe ( // why
                                *a || *b
                                // end
                            );

                        return value;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int M()
                    {
                        return ↓unsafe  ( sizeof(int)	)↑;
                    }
                }
                """,
                """
                class C
                {
                    int M()
                    {
                        return unsafe (sizeof(int));
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UnsafeExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_missing_whitespace_after_keyword_takes_one_space() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    int M()
                    {
                        return ↓unsafe(sizeof(int))↑;
                    }
                }
                """,
                """
                class C
                {
                    int M()
                    {
                        return unsafe (sizeof(int));
                    }
                }
                """
            );
}
