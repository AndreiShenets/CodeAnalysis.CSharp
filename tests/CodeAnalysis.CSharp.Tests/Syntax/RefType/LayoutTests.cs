using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefType;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_inline_spacing_and_every_authored_internal_break_choice() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref  int Inline { get; }

                public abstract ref
                    int Separated { get; }

                public abstract ref /* reference */  readonly  int ReadonlyInline { get; }

                public abstract ref
                    readonly int KeywordBreak { get; }

                public abstract ref readonly
                    int TypeBreak { get; }

                public abstract ref
                    readonly
                    int BothBreaks { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines
    )]
    public Task Fix_both_internal_boundaries_without_joining_or_accumulating_indentation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract ↓ref


            readonly


                        int↑ P { get; }
            }
            """,
            """
            abstract class C
            {
                public abstract ref
                    readonly
                    int P { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(DelegateDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_ref_without_readonly_preserves_the_authored_type_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            delegate
                ↓ref

            int↑
                D();
            """,
            """
            delegate
                ref
                int
                D();
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment
    )]
    public Task Fix_comment_required_keyword_break_does_not_split_the_remaining_inline_boundary() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract ↓ref /* reference
             exact interior */ readonly  int↑ P { get; }
            }
            """,
            """
            abstract class C
            {
                public abstract ref /* reference
             exact interior */
                    readonly  int P { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_boundary_comments_use_the_following_parts_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract ↓ref // reference

            // mutability
            readonly

            /* result */ int↑ P { get; }
            }
            """,
            """
            abstract class C
            {
                public abstract ref // reference
                    // mutability
                    readonly
                    /* result */
                    int P { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_type_start_preserves_preformatted_child_interior_and_unformatted_parent_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            abstract class C
            {
                public abstract
             ↓ref

            readonly
            System.Collections.Generic.Dictionary<
                        string,
                        int
                    >↑

              P { get; }
            }
            """,
            """
            abstract class C
            {
                public abstract
             ref
                    readonly
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    >

              P { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_preformatted_multiline_type_interiors_attached_to_keywords() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            abstract class C
            {
                public abstract ref readonly System.Collections.Generic.List<
                    int
                > Generic { get; }

                public abstract ref (
                    int first,
                    int second
                ) Tuple { get; }

                public abstract ref readonly System
                    .Int32 Qualified { get; }

                public abstract ref int[
                    ,
                ] Array { get; }

                public abstract ref readonly int
                    ? Nullable { get; }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(RefTypeSyntax),
        typeof(PropertyDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.LineEndingMismatch,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        EndOfLine = LineEnding.Lf,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_owned_endings_preserves_preformatted_type_interior_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithEndOfLine("lf")
            .VerifyAsync(
                "abstract class C\n{\n    public abstract ↓ref\r\n        readonly\r\n        System.Collections.Generic.List<\r\n            int\r\n        >↑ P { get; }\n}",
                "abstract class C\n{\n    public abstract ref\n        readonly\n        System.Collections.Generic.List<\r\n            int\r\n        > P { get; }\n}"
            );
}
