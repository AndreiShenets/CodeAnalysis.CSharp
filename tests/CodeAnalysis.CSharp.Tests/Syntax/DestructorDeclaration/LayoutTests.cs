using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.DestructorDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_destructor_forms() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class Block
                {
                    ~Block() { }
                }

                class Arrow
                {
                    unsafe ~Arrow() => System.GC.KeepAlive(this);
                }

                class External
                {
                    extern unsafe ~External();
                }

                record Record
                {
                    unsafe extern ~Record();
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_whitespace_only_tilde_name_and_parameter_boundaries_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓~
                        C
                        () { }↑
                }
                """,
                """
                class C
                {
                    ~C() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_tilde_and_parameter_boundaries_keep_separation_at_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓~ /* name */
                C // parameters

                () { }↑
                }
                """,
                """
                class C
                {
                    ~ /* name */
                        C // parameters
                        ()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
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
    public Task Fix_modifier_continuations_share_one_level_and_guarded_semicolon_uses_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    ↓unsafe

                extern ~C()

                         /* terminator */ ;↑
                }
                """,
                """
                class C
                {
                    unsafe
                        extern ~C()
                    /* terminator */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_multiline_header_moves_compact_block_intact_and_removes_body_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    ↓unsafe
                ~C()


                        { }↑
                }
                """,
                """
                class C
                {
                    unsafe
                        ~C()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(BlockSyntax),
            typeof(DestructorDeclarationSyntax),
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
                    ↓[System.Obsolete] ~C() {
                        System.GC.KeepAlive(this);
                    }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    ~C()
                    {
                        System.GC.KeepAlive(this);
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrowExpressionClauseSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_modifier_break_keeps_trailing_arrow_clause_attached() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                class C
                {
                    ↓unsafe
                ~C() => System.GC.KeepAlive(this);↑
                }
                """,
                """
                class C
                {
                    unsafe
                        ~C() => System.GC.KeepAlive(this);
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_expression_semicolon_below_multiline_comment_separates_terminator_and_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] ~C() =>
                        System.GC.KeepAlive(this) /* end
                 exact */ ;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    ~C() =>
                        System.GC.KeepAlive(this) /* end
                 exact */
                    ;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_host_separates_attribute_sequence_and_preserves_compact_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.Diagnostics.DebuggerStepThrough] ~C()
                    { }↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.Diagnostics.DebuggerStepThrough]
                    ~C()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(AttributeListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Documentation
        )
    ]
    public Task No_diagnostic_when_only_attribute_exterior_is_multiline() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Block
            {
                /// <summary>
                /// Documentation stays exterior.
                /// </summary>
                [System.Obsolete]
                ~Block() { }
            }

            class Arrow
            {
                [System.Obsolete]
                [System.Diagnostics.DebuggerStepThrough]
                ~Arrow() => System.GC.KeepAlive(this);
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ParameterListSyntax),
            typeof(DestructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            ExplicitUniqueAttribute = "Empty-interior join precedes host classification"
        )
    ]
    public Task Fix_empty_parameter_join_precedes_attribute_classification() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] ~C↓(
                    )↑ { }
                }
                """,
                """
                class C
                {
                    [System.Obsolete] ~C() { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A]~C(){ }↑
            }

            class D
            {
                ↓extern~D();↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A] ~C() { }
            }

            class D
            {
                extern ~D();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(DestructorDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_implementation_boundaries() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A] 	[B(false)]  extern  ~  C  ()  ;↑
            }

            class D
            {
                ↓~D()  { }↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A][B(false)] extern ~C();
            }

            class D
            {
                ~D() { }
            }
            """
        );
}
