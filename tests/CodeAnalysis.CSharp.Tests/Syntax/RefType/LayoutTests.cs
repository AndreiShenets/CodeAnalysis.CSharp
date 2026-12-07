using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task No_diagnostic_for_compact_types_comment_protected_gap_and_authored_breaks() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref int Inline();

                public abstract ref
                    int Separated();

                public abstract ref /* reference */  readonly int ReadonlyInline();

                public abstract ref
                    readonly int KeywordBreak();

                public abstract ref readonly
                    int TypeBreak();

                public abstract ref
                    readonly
                    int BothBreaks();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_owned_boundaries_at_one_continuation_preserves_the_preformatted_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓ref // reference

            // mutability
            readonly

            /* result */ System.Collections.Generic.List<
                        int
                    >↑ M()
                {
                    throw new System.Exception();
                }
            }
            """,
            """
            class C
            {
                ref // reference
                    // mutability
                    readonly
                    /* result */
                    System.Collections.Generic.List<
                        int
                    > M()
                {
                    throw new System.Exception();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_comment_required_keyword_break_does_not_split_the_remaining_inline_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public ↓ref /* reference
             exact interior */ readonly int↑ M()
                {
                    throw new System.Exception();
                }
            }
            """,
            """
            class C
            {
                public ref /* reference
             exact interior */
                    readonly int M()
                {
                    throw new System.Exception();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(DelegateDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_underlying_type_starts_its_own_line_after_ref_or_readonly_only_while_it_stays_multiline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            delegate
                ↓ref readonly System.Collections.Generic.List<
                    int
                >↑
                D();

            delegate
                ↓ref System.Collections.Generic.List<
                    int
                >↑
                E();

            delegate
                ref ↓int
                    ?↑
                F();
            """,
            """
            delegate
                ref readonly
                System.Collections.Generic.List<
                    int
                >
                D();

            delegate
                ref
                System.Collections.Generic.List<
                    int
                >
                E();

            delegate
                ref int?
                F();
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_already_continued_return_uses_the_nested_declarations_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Outer
            {
                abstract class Inner
                {
                    public
                        abstract
                        ↓ref
            readonly
            int↑ M();
                }
            }
            """,
            """
            class Outer
            {
                abstract class Inner
                {
                    public
                        abstract
                        ref
                        readonly
                        int M();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_authored_break_after_host_leading_ref_continuing_one_level_beyond() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                ref
                    readonly
                    int M();

                ref
                    int N();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_between_ref_readonly_and_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract ↓ref 	int↑ M();

                public abstract ↓ref 	readonly  int↑ N();
            }
            """,
            """
            abstract class C
            {
                public abstract ref int M();

                public abstract ref readonly int N();
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_before_tuple_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract ↓ref(int, int)↑ M();

                public abstract ↓ref readonly(int, int)↑ N();
            }
            """,
            """
            abstract class C
            {
                public abstract ref (int, int) M();

                public abstract ref readonly (int, int) N();
            }
            """
        );
}
