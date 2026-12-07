using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.OperatorDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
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
    public Task No_diagnostic_for_compact_operators_with_exterior_comment_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                [System.Obsolete]
                public static C operator -(C value) => value; /* exterior
             exact */

                public static C operator checked -(C value) => value;
                public static C operator >>>(C value, int count) => value;
                public void operator +=(C other) { }
                public void operator checked +=(C other) { }
                public void operator ++() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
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
                    C
                    operator
                    - // operand
                    (C value)
                    => value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_continuations_gaps_and_parameter_attachment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                  static
                            C

                   operator
                                -

                      (C value) => value;↑
                }
                """,
                """
                class C
                {
                    public
                        static
                        C
                        operator
                        -(C value) => value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_join_removes_only_multiline_trigger_before_attribute_and_body_placement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public void operator ++

                        () { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete] public void operator ++() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_parameter_opener_uses_flat_continuation_without_joining() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static C operator - // operand

                              (C value) => value;↑
                }
                """,
                """
                class C
                {
                    public static C operator - // operand
                        (C value) => value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(QualifiedNameSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_return_type_separates_modifiers_and_operator_component() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public static System.Collections.Generic.IEnumerable<
                            C
                        > operator -(C value) => null;↑
                }
                """,
                """
                class C
                {
                    public static
                        System.Collections.Generic.IEnumerable<
                            C
                        >
                        operator -(C value)
                            => null;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attribute_sequence_separates_from_multiline_header() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)] public
                        static C operator -(C value) => value;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                        static C operator -(C value) => value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(OperatorDeclarationSyntax),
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
                        void operator ++() { }↑
                }
                """,
                """
                class C
                {
                    public
                        void operator ++()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_preformatted_multiline_body_moves_intact_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public void operator ++() {
                        return;
                    }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public void operator ++()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(OperatorDeclarationSyntax),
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
                    ↓public static C operator -(C value) /* header
                 exact */ => value;↑
                }
                """,
                """
                class C
                {
                    public static C operator -(C value) /* header
                 exact */
                        => value;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_standalone_semicolons_after_bodyless_header_and_arrow_use_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    ↓static abstract T operator -(T value)

                          ;↑

                    ↓static virtual T operator +(T value)
                        => value
                          ;↑
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static abstract T operator -(T value)
                    ;

                    static virtual T operator +(T value)
                        => value
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_header_comments_follow_components_and_terminator_comment_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    ↓static /* lifetime
                     exact */ abstract T

                      /* operator
                       detail */ operator -(T value)

                          /* terminator
                           detail */ ;↑
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    static /* lifetime
                     exact */
                        abstract T
                        /* operator
                         detail */
                        operator -(T value)
                    /* terminator
                     detail */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_semicolon_after_trailing_multiline_comment_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                interface I<T> where T : I<T>
                {
                    ↓[System.Obsolete] static abstract T operator -(T value) /* trailing
                      exact */ ;↑
                }
                """,
                """
                interface I<T> where T : I<T>
                {
                    [System.Obsolete]
                    static abstract T operator -(T value) /* trailing
                      exact */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(OperatorDeclarationSyntax),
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
                public static C operator -(C value) => value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ExplicitInterfaceSpecifierSyntax),
            typeof(OperatorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_continued_specifier_with_separated_operator_at_specifier_baseline_plus_one() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I<T> where T : I<T>
            {
                static abstract T operator -(T value);

                static abstract T operator +(T value);
            }

            class C : I<C>
            {
                static C
                    I<C>.
                        operator -(C value) => value;

                static C I<C>
                    .operator +(C value) => value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_operator_headers_and_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                ↓[A][B]public static C operator-(C x)=> x;↑

                ↓public static C operator checked-(C x)=> x;↑

                ↓public void operator++(){ }↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                [A][B] public static C operator -(C x) => x;

                public static C operator checked -(C x) => x;

                public void operator ++() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_operator_headers_and_bodies() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                ↓[A]  [B]  public	static  C  operator  - (C x)  => x  ;↑

                ↓public  static  C  operator  checked	-  (C x)  => x  ;↑

                ↓public  void  operator  ++  ()  { }↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverageAttribute;

            class C
            {
                [A][B] public static C operator -(C x) => x;

                public static C operator checked -(C x) => x;

                public void operator ++() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(InterfaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_before_abstract_operator_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I<T> where T : I<T>
            {
                ↓static  abstract	T  operator  - (T value)  ;↑
            }
            """,
            """
            interface I<T> where T : I<T>
            {
                static abstract T operator -(T value);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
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
            interface I<T> where T : I<T>
            {
                static abstract T operator -(T value);
            }

            struct C : I<C>
            {
                ↓static  C  I<C>.	operator  -  (C x)  => x  ;↑
            }
            """,
            """
            interface I<T> where T : I<T>
            {
                static abstract T operator -(T value);
            }

            struct C : I<C>
            {
                static C I<C>.operator -(C x) => x;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(OperatorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_parameter_type_break_keeps_arrow_on_the_header_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public static int operator +(C a, ↓int
                        []↑ b) => 0;
                }
                """,
                """
                class C
                {
                    public static int operator +(C a, int[] b) => 0;
                }
                """
            );
}
