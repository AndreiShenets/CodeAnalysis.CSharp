using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiple_modifier_continuations_share_one_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓protected

                internal extern
                C(int value)
                ;↑
                }
                """,
                """
                class C
                {
                    protected
                        internal extern
                        C(int value)
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_constructor_owned_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                public C() { }
                public extern C(int value);
                static C() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_parameter_opener_and_header_comment_gaps_without_changing_list_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public /* access */

                /* name
                  detail */ C // parameters

                (int value) { }↑
                }
                """,
                """
                class C
                {
                    public /* access */
                        /* name
                          detail */
                        C // parameters
                        (int value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_extern_header_and_guarded_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public

                extern
                C()

                         /* terminator */ ;↑
                }
                """,
                """
                class C
                {
                    public
                        extern
                        C()
                    /* terminator */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_body_start_and_guarding_comment_keep_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        C()

                // body
                  { }↑
                }
                """,
                """
                class C
                {
                    public
                        C()
                    // body
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_base_and_this_initializer_starts_use_flat_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        C() : this(0) { }↑

                    ↓public C(int value)

                 /* initializer */ : base()
                    { }↑
                }
                """,
                """
                class C
                {
                    public
                        C()
                        : this(0)
                    { }

                    public C(int value)
                        /* initializer */
                        : base()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_multiline_initializer_moves_intact_and_repositions_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    ↓C() : base(
                            "message"
                        ) { }↑
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : base(
                            "message"
                        )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_separated_this_initializer_requires_leading_arrow_without_changing_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public C()
                        : this(0) => System.GC.KeepAlive(this);↑

                    C(int value) { }
                }
                """,
                """
                class C
                {
                    public C()
                        : this(0)
                        => System.GC.KeepAlive(this);

                    C(int value) { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_trailing_colon_also_requires_leading_arrow_at_declaration_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public C() :
                        base() /* initializer */

                 /* clause */ => System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    public C() :
                        base() /* initializer */
                        /* clause */
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.MultilineComment
                | TriviaKind.BlockComment
        )
    ]
    public Task Fix_expression_semicolon_below_trailing_multiline_comment_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] C() =>
                        System.GC.KeepAlive(this) /* end
                 exact */ /* adjacent */ ;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C() =>
                        System.GC.KeepAlive(this) /* end
                 exact */ /* adjacent */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Documentation,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_header_separates_attribute_sequence_and_removes_list_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    /// <summary>Exterior documentation.</summary>
                    ↓[System.Obsolete]

                    [System.CLSCompliant(false)] public
                        C(int value) { }↑
                }
                """,
                """
                class C
                {
                    /// <summary>Exterior documentation.</summary>
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    public
                        C(int value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_body_or_standalone_terminator_separates_attributes_at_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] C()
                    { }↑

                    ↓[System.Obsolete] public extern C(int value)
                    ;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    C()
                    { }

                    [System.Obsolete]
                    public extern C(int value)
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia =
                TriviaKind.LineComment
                | TriviaKind.BlockComment
                | TriviaKind.Directive
        )
    ]
    public Task Fix_attribute_boundary_comments_and_directive_remain_in_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] /* attached */
                #pragma warning disable CS0618
                // header
                    public
                        C() { }↑
                #pragma warning restore CS0618
                }
                """,
                """
                class C
                {
                    [System.Obsolete] /* attached */
                #pragma warning disable CS0618
                    // header
                    public
                        C()
                    { }
                #pragma warning restore CS0618
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia =
                TriviaKind.Documentation
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_when_only_exterior_trivia_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Documentation stays exterior.
                /// </summary>
                /* exterior
                   exact */
                [System.Obsolete] C() { } /* attached
             keep interior */
                [System.Obsolete] C(int v) => System.GC.Collect(); /* attached
             keep interior */
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_authored_and_multiline_attribute_separation_keep_single_line_bodies_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.CLSCompliant(false)]
                            C() { }↑

                    ↓[
                        System.Obsolete
                    ] C(int value) { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.CLSCompliant(false)]
                    C() { }

                    [
                        System.Obsolete
                    ]
                    C(int value) { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_multiline_body_start_preserves_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓C() {
                        return;
                    }↑
                }
                """,
                """
                class C
                {
                    C()
                    {
                        return;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_preformatted_multiline_parameters_separate_attributes_initializer_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] public C(
                        int first,
                        int second
                    ) : base() { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    public C(
                        int first,
                        int second
                    )
                        : base()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_continued_name_and_body_preserve_preformatted_parameter_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                 C(
                            int value
                        ) { }↑
                }
                """,
                """
                class C
                {
                    public
                        C(
                            int value
                        )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_partial_defining_and_implementing_constructor_headers_independently() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public
                partial C(int value)
                        ;↑

                    public partial C(int value) { }

                    public partial C(string value);

                    ↓public partial
                C(string value) { }↑
                }
                """,
                """
                partial class C
                {
                    public
                        partial C(int value)
                    ;

                    public partial C(int value) { }

                    public partial C(string value);

                    public partial
                        C(string value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_extern_partial_implementation_and_defining_semicolons() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                partial class C
                {
                    ↓public partial C()
                        ;↑

                    ↓public extern
                partial C()
                        ;↑
                }
                """,
                """
                partial class C
                {
                    public partial C()
                    ;

                    public extern
                        partial C()
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_parameter_join_precedes_attribute_initializer_and_body_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] C↓(
                    )↑ : base() { }
                }
                """,
                """
                class C
                {
                    [System.Obsolete] C() : base() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine,
            ExplicitUniqueAttribute = "Whitespace-only parameter-opener join"
        )
    ]
    public Task Fix_joins_static_and_instance_names_to_parameter_openers() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓static C
                    () { }↑

                    ↓public C

                        (int value) { }↑
                }
                """,
                """
                class C
                {
                    static C() { }

                    public C(int value) { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A]public C(): this(0){ }↑

                ↓C(int x)=> System.Console.WriteLine(x);↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A] public C() : this(0) { }

                C(int x) => System.Console.WriteLine(x);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A] 	[B(false)]  protected  internal  C  ()  : this(0)  { }↑

                ↓C(int x)  => System.Console.WriteLine(x)  ;↑

                ↓public extern C(string text)  ;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A][B(false)] protected internal C() : this(0) { }

                C(int x) => System.Console.WriteLine(x);

                public extern C(string text);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_argument_break_keeps_initializer_and_body_on_the_header_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C() : this(↓-
                        1↑) { }

                    C(int a) { }
                }
                """,
                """
                class C
                {
                    C() : this(-1) { }

                    C(int a) { }
                }
                """
            );
}
