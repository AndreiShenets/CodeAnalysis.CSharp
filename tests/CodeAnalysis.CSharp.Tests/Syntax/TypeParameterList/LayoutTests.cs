using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterList;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_attribute_span_preserves_preformatted_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<[
                        A("unchanged")
                    ]
                    T>↑
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """,
                """
                class C<
                    [
                        A("unchanged")
                    ]
                    T
                >
                { }

                class AAttribute : System.Attribute
                {
                    public AAttribute(string value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_short_inline_lists_regardless_of_entry_count() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class One<T> { }

            class Many<T, U, V, W, X, Y, Z> { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_canonical_single_entry_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<
                T
            >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_multiline_exterior_content() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /* preceding
             * documentation */
            class C<T, U> /* following
               explanation */
                where T : class
                where U : class
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_single_entry_physical_multiline_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<T
                >↑
                { }
                """,
                """
                class C<
                    T
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_owned_gaps_and_whitespace_only_comma_join_before_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<


                T

                   , U,

                V

                    >↑
                { }
                """,
                """
                class C<
                    T,
                    U,
                    V
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_comma_join_removes_the_lists_only_break_and_keeps_it_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<T
                , U>↑
                { }
                """,
                """
                class C<T, U>
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_boundary_comments_select_entry_comma_and_closer_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<  // opener


                // first
                T  /* entry */

                /* comma */ , // separator

                /* second */ U   // last

                    // closer

                    >↑
                { }
                """,
                """
                class C<  // opener
                    // first
                    T  /* entry */
                    /* comma */
                    , // separator
                    /* second */
                    U   // last
                    // closer
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_opener_comment_span_triggers_shape_without_moving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓< /* opener
                  exact interior */ T>↑
                { }
                """,
                """
                class C< /* opener
                  exact interior */
                    T
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Directive | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_directive_protected_comma_and_adjacent_owned_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C↓<

                #region Entries

                T

                #pragma warning disable CS0618

                , U

                #endregion

                    /* closer */ >↑
                { }
                """,
                """
                class C<
                #region Entries
                    T
                #pragma warning disable CS0618
                    ,
                    U
                #endregion
                    /* closer */
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_delegated_variance_comment_break_without_interior_edits() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I↓<in /* delegated
                 exact

                   interior */ T>↑
                { }
                """,
                """
                interface I<
                    in /* delegated
                 exact

                   interior */ T
                >
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_canonical_list_with_irregular_delegated_entry() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<
                in   /* opaque */  T,
                out U
            >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_inline_comments_without_physical_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I< /* opener */ in /* variance */ T, out U /* end */ >
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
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
            class C↓<T,U>↑;

            class D<T>;
            """,
            """
            class C<T, U>;

            class D<T>;
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterListSyntax),
            typeof(ClassDeclarationSyntax),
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
            class C↓< T ,  U	>↑;

            class D↓< T >↑;
            """,
            """
            class C<T, U>;

            class D<T>;
            """
        );
}
