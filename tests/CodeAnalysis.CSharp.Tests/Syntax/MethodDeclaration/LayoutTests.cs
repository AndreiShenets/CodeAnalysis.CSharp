using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MethodDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_preformatted_multiline_generic_return_type() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    M()
                        => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_generic_return_type_separates_modifiers_and_name_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public System.Collections.Generic.Dictionary<
                        string,
                        int
                    > M() => null;↑
            }
            """,
            """
            class C
            {
                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >
                    M()
                        => null;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            ExplicitUniqueAttribute =
                "Specifier comment correction composes with attribute and compact-body placement in one fix"
        )
    ]
    public Task Fix_specifier_comment_boundary_reconciles_attributes_and_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓[System.Obsolete] void System.IDisposable /* interface
                 exact */ .Dispose() { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    [System.Obsolete]
                    void System.IDisposable /* interface
                 exact */
                        .Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute =
                "Identifier movement updates host-owned constraint-section starts but not the first-header arrow baseline"
        )
    ]
    public Task Fix_identifier_movement_recalculates_constraint_section_but_preserves_arrow_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    int M<T>() where T : class;
                }

                class C : I
                {
                    ↓int
                        I.
                        M<T>()
                            where T : class
                        => 0;↑
                }
                """,
                """
                interface I
                {
                    int M<T>() where T : class;
                }

                class C : I
                {
                    int
                        I.
                            M<T>()
                                where T : class
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute =
                "Nested interface reabstraction preserves declaration-relative semicolon placement"
        )
    ]
    public Task Fix_nested_reabstraction_identifier_preserves_semicolon_at_first_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M();
                }

                interface Outer
                {
                    interface J : I
                    {
                        ↓abstract void
                            I
                                .
                            M()
                        ;↑
                    }
                }
                """,
                """
                interface I
                {
                    void M();
                }

                interface Outer
                {
                    interface J : I
                    {
                        abstract void
                            I
                                .
                                M()
                        ;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute =
                "Separated terminal dot and following identifier align independently at specifier baseline plus one"
        )
    ]
    public Task Fix_continued_specifier_with_separated_dot_and_identifier_does_not_accumulate_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓void
                        System.IDisposable
                .
                Dispose()
                    { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable
                            .
                            Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute =
                "Host-owned following identifier continues an already continued specifier with an inline dot"
        )
    ]
    public Task Fix_identifier_after_continued_specifier_uses_specifier_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓void
                        System.IDisposable.

                        Dispose()
                    { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable.
                            Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            ExplicitUniqueAttribute =
                "Delegated qualified-name continuation does not reset the following identifier baseline"
        )
    ]
    public Task Fix_identifier_uses_specifier_start_not_last_qualified_name_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓void
                        System. // namespace
                            IDisposable.
                        Dispose()
                    { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System. // namespace
                            IDisposable.
                            Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            ExplicitUniqueAttribute =
                "Host-owned comment-required identifier break continues the specifier without changing trailing-comment interiors"
        )
    ]
    public Task Fix_comment_required_identifier_break_uses_continued_specifier_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.IDisposable
                {
                    ↓void
                        System.IDisposable. /* member
                 exact */ Dispose()
                    { }↑
                }
                """,
                """
                class C : System.IDisposable
                {
                    void
                        System.IDisposable. /* member
                 exact */
                            Dispose()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_two_fitting_inline_clauses_with_three_type_parameters() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I { }

            class C
            {
                void M<T, U, V>() where T : I where U : I { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_one_authored_clause_break_moves_all_sibling_starts_without_changing_clause_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T, U>() where T : class, new()
                        where U : class
                    { }↑
                }
                """,
                """
                class C
                {
                    void M<T, U>()
                        where T : class, new()
                        where U : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.BlockComment
                | TriviaKind.LineComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_boundary_comments_follow_flat_components_without_accumulating_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public /* access */

                static // lifetime
                // result type
                string
                /* method
                   explanation */
                M() =>
                        string.Empty;↑
                }
                """,
                """
                class C
                {
                    public /* access */
                        static // lifetime
                        // result type
                        string
                        /* method
                           explanation */
                        M() =>
                            string.Empty;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.BlockComment
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_compact_methods_with_inline_and_exterior_comments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete] static void M() { } /* exterior
             exact */
                int N() => 0 /* inline */  ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_flat_continuations_and_comment_guarded_parameter_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public
                    static
                    void
                    M<T, U> // parameters
                    (T first, U second)
                        where T : class
                        where U : class
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_boundaries_use_one_flat_continuation_and_name_relative_constraint_section() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                static

                            void

                M

                <T, U>(T first, U second)

                    where T : class
                            where U : class
                        { }↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        void
                        M<T, U>(T first, U second)
                            where T : class
                            where U : class
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_parameter_opener_uses_flat_continuation_without_shifting_list_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M<T> // parameters

                              (T value)
                    { }↑
                }
                """,
                """
                class C
                {
                    void M<T> // parameters
                        (T value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_attribute_sequence_separates_from_multiline_header_and_removes_list_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete]

                    [System.Diagnostics.DebuggerStepThrough] /* attached */ static
                        void M()
                    { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough] /* attached */
                    static
                        void M()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia =
                TriviaKind.Documentation
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_when_documentation_and_attribute_contents_alone_are_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Exact documentation.
                /// </summary>
                [
                    System.Obsolete(/* attribute
             exact */
                        "old"
                    )
                ]
                void M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_multiline_header_moves_compact_empty_body_intact_to_first_header_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        static void M() { }↑
                }
                """,
                """
                class C
                {
                    public
                        static void M()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_body_boundary_removes_structural_gaps_but_preserves_header_comment_and_separate_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓void M() /* header */


                    {
                    }↑
                }
                """,
                """
                class C
                {
                    void M() /* header */
                    {
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_bodyless_header_and_standalone_semicolon_use_distinct_continuation_and_declaration_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    ↓int

                                M()


                            ;↑
                }
                """,
                """
                interface I
                {
                    int
                        M()
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_standalone_semicolon_alone_requires_attribute_header_separation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    ↓[System.Obsolete] void M()
                    ;↑
                }
                """,
                """
                interface I
                {
                    [System.Obsolete]
                    void M()
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task
        Fix_expression_semicolon_comment_separates_terminator_and_attributes_without_changing_arrow_interior() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .VerifyAsync(
                    """
                    class C
                    {
                        ↓[System.Obsolete] public int M() =>
                            1 /* explanation
                     unchanged */;↑
                    }
                    """,
                    """
                    class C
                    {
                        [System.Obsolete]
                        public int M() =>
                            1 /* explanation
                     unchanged */
                        ;
                    }
                    """
                );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.EntryCount,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_constraint_count_expansion_requires_leading_arrow_at_first_header_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int M<T, U, V>() where T : class where U : class where V : class => 0;↑
                }
                """,
                """
                class C
                {
                    int M<T, U, V>()
                        where T : class
                        where U : class
                        where V : class
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_header_comment_requires_leading_arrow_without_changing_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int M() /* header
                 exact */ => 0;↑
                }
                """,
                """
                class C
                {
                    int M() /* header
                 exact */
                        => 0;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_parameter_join_precedes_attribute_section_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] void M<T>↓(
                    )↑ where T : class { }
                }
                """,
                """
                class C
                {
                    [System.Obsolete] void M<T>() where T : class { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Whitespace-only opener joins"
        )
    ]
    public Task Fix_joins_name_type_parameter_and_parameter_openers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I
                {
                    void M();
                }

                abstract class C : I
                {
                    ↓void M
                    (int value) { }↑

                    ↓public abstract T N
                        <T>

                    (T value);↑

                    ↓void I.M

                            () { }↑
                }
                """,
                """
                interface I
                {
                    void M();
                }

                abstract class C : I
                {
                    void M(int value) { }

                    public abstract T N<T>(T value);

                    void I.M() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_method_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            abstract class C
            {
                ↓[A][B]static@C@M<T>()where T : class=> null;↑

                ↓public static void N(){ }↑

                public abstract void P();
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            abstract class C
            {
                [A][B] static @C @M<T>() where T : class => null;

                public static void N() { }

                public abstract void P();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_method_parts() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            abstract class C
            {
                ↓[A]  [B]	 static  @C  @M <T> ()  where T : class  => null  ;↑

                ↓public  static  void  N ()  { }↑

                ↓public  abstract  void  P ()  ;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            abstract class C
            {
                [A][B] static @C @M<T>() where T : class => null;

                public static void N() { }

                public abstract void P();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(StructDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_after_interface_specifier() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                void M();
            }

            struct C : I
            {
                ↓void  I.	 M  ()  { }↑
            }
            """,
            """
            interface I
            {
                void M();
            }

            struct C : I
            {
                void I.M() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_type_breaks_keep_header_arrow_and_compact_body_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Threading.Tasks;

            class C
            {
                async ↓Task
                    <int>↑ M(Task<int> t) => await t;

                int P(System.↓Func
                    <int, int>↑ selector) => 0;

                void Q(System.↓Action
                    <int>↑ x) { }
            }
            """,
            """
            using System.Threading.Tasks;

            class C
            {
                async Task<int> M(Task<int> t) => await t;

                int P(System.Func<int, int> selector) => 0;

                void Q(System.Action<int> x) { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MethodDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_joinable_return_type_break_places_parameters_and_arrow_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓int
                    [] M(int a,
                        int b) => null;↑
                }
                """,
                """
                class C
                {
                    int[] M(
                        int a,
                        int b
                    )
                        => null;
                }
                """
            );
}
