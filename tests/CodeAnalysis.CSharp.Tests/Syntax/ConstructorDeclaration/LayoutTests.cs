using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorDeclaration;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiple_modifier_continuations_share_one_level_and_preserve_inline_spacing() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓protected

                internal   extern
                C(int value)
                ;↑
                }
                """,
                """
                class C
                {
                    protected
                        internal   extern
                        C(int value)
                    ;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_compact_bodies_inline_spacing_and_constructor_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() { }
                C(int x) {}
                [System.Obsolete] C(string x) { /* reserved */ }
                C(bool x) => System.GC.KeepAlive(x);
                public extern C(double x) ;
                static C() { }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ParameterListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_protected_parameter_opener_and_header_comment_gaps_without_changing_list_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public /* access */

                /* name
                  detail */ C // parameters

                (int x, int y) { }↑
                }
                """,
                """
                class C
                {
                    public /* access */
                        /* name
                          detail */
                        C // parameters
                        (int x, int y)
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_extern_header_and_guarded_standalone_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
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
    )]
    public Task Fix_body_start_and_guarding_comment_keep_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_leading_exterior_comment_does_not_independently_move_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓/* exterior
                       exact */ public C() { }↑
                }
                """,
                """
                class C
                {
                    /* exterior
                       exact */
                    public C() { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_continued_name_separates_initializer_at_flat_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public
                        C() : base() { }↑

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
                        : base()
                    { }

                    public C(int value)
                        /* initializer */
                        : base()
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ConstructorInitializerSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_multiline_initializer_moves_intact_and_repositions_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_separated_initializer_requires_leading_arrow_without_changing_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓public C()
                        : base() => System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    public C()
                        : base()
                        => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_trailing_colon_also_requires_leading_arrow_at_declaration_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ArrowExpressionClauseSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_authored_arrow_choices_and_preformatted_protected_expression() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() => System.GC.KeepAlive(this);

                C(int x) =>
                    System.GC.KeepAlive(x);

                C(string x)
                    => System.GC.KeepAlive(x);

                static C()
                    => // body
                        System.GC.KeepAlive(0);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment | TriviaKind.BlockComment
    )]
    public Task Fix_expression_semicolon_below_trailing_multiline_comment_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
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
    )]
    public Task Fix_multiline_header_separates_attribute_sequence_and_preserves_exterior_grouping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_body_or_standalone_terminator_separates_attributes_at_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment | TriviaKind.Directive
    )]
    public Task Fix_attribute_boundary_comments_and_directive_remain_in_order() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment
    )]
    public Task No_diagnostic_when_only_documentation_or_terminator_trivia_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                /// <summary>
                /// Documentation stays exterior.
                /// </summary>
                [System.Obsolete] C() { } /* attached
             keep interior */
                [System.Obsolete] C(int value) => System.GC.KeepAlive(value); /* attached
             keep interior */
            }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_authored_and_multiline_attribute_separation_keep_single_line_bodies_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete]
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
                    C() { }

                    [
                        System.Obsolete
                    ]
                    C(int value) { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(BlockSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_preformatted_multiline_body_moves_opener_without_changing_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓C() {
                        System.GC.KeepAlive(this);

                        return;
                    }↑
                }
                """,
                """
                class C
                {
                    C()
                    {
                        System.GC.KeepAlive(this);

                        return;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(ConstructorDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_preformatted_multiline_parameters_separate_attributes_initializer_and_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_continued_name_and_body_preserve_preformatted_parameter_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_partial_defining_and_implementing_constructor_headers_independently() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    [TestArea(
        typeof(ConstructorDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_extern_partial_implementation_and_defining_semicolons() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}
