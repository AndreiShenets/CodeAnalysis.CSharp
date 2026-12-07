using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExtensionBlockDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_inline_headers_and_compact_empty_bodies() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension(string value) { }

                extension<T>(T value) where T : class, new() { }

                extension<T, U>((T, U) value)
                    where T : class
                    where U : struct
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_aligned_section_and_expanded_member_body() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            static class Extensions
            {
                extension<T, U, V>((T, U, V) value)
                    where T : class
                    where U : class
                    where V : class
                {
                    public T First() => value.Item1;

                    public U Second() => value.Item2;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_whitespace_only_type_parameter_and_receiver_breaks_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension
                <T>
                (T value)
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_realigns_detached_multiline_type_parameters_with_attached_multiline_receiver() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension
                <
                            TFirstElement,
                  TSecondElement
                            >(
                (TFirstElement, TSecondElement) v
                        )
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<
                        TFirstElement,
                        TSecondElement
                    >(
                        (TFirstElement, TSecondElement) v
                    )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_receiver_opener_joins_extension_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension

                        (string value)
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_receiver_opener_uses_flat_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T> // receiver
                (T value) where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T> // receiver
                        (T value)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_clause_start_through_extension_host() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T>(T value)
                where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T>(T value)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_three_fitting_clauses_as_one_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U, V>((T, U, V) value) where T : class where U : class where V : class { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U, V>((T, U, V) value)
                        where T : class
                        where U : class
                        where V : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_mixed_clause_starts_expand_the_whole_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U>((T, U) value) where T : class
                        where U : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>((T, U) value)
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_section_after_canonical_receiver_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension<T, U>(
                        (T, U) value
                    ) where T : class where U : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension<T, U>(
                        (T, U) value
                    )
                        where T : class
                        where U : class
                    { }
                }
                """
            );

    // Unlike a class with a continued name, an extension has no name continuation:
    // detached lists never raise the section above the declaration baseline + 1.
    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_section_after_detached_lists_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension // type parameters
                        <T> // receiver
                        (T value)
                            where T : class
                    { }↑
                }
                """,
                """
                static class Extensions
                {
                    extension // type parameters
                        <T> // receiver
                        (T value)
                        where T : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_member_bearing_body_and_inline_post_brace_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension(string value) { public int First() => value.Length; public int Second() => value.Length; };↑
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    {
                        public int First() => value.Length;
                        public int Second() => value.Length;
                    };
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_multiline_header_moves_compact_body_and_standalone_terminator_to_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension(
                        string value
                    ) { }
                            ;↑
                }
                """,
                """
                static class Extensions
                {
                    extension(
                        string value
                    )
                    { }
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_empty_multiline_body_removes_structural_gaps_without_collapsing_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension(string value)

                      {


                      }↑
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    {
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_comment_only_body_places_closer_at_declaration_and_comments_at_member_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension(string value) { // opener

                    /* body
                      exact */

                      }↑
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    { // opener
                        /* body
                          exact */
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            static class Extensions
            {
                ↓extension<T>(T x)where T : class{ }↑
            }
            """,
            """
            static class Extensions
            {
                extension<T>(T x) where T : class { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_body_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            static class Extensions
            {
                ↓extension 	<T>  (T x)  where T : class  { }↑

                ↓extension  (string x)  { }↑
            }
            """,
            """
            static class Extensions
            {
                extension<T>(T x) where T : class { }

                extension(string x) { }
            }
            """
        );
}
