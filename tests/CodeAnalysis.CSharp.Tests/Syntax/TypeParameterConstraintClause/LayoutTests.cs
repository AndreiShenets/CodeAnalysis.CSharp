using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TypeParameterConstraintClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            ExplicitUniqueAttribute = "Clause-owned interiors; parent section placement is established"
        )
    ]
    public Task Fix_multiline_clause_moves_colon_and_chops_constraints() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T : class
                , System.IDisposable,
                new()↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class,
                            System.IDisposable,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_leading_colon_joins_first_constraint_across_structural_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T
                        :


                class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_trailing_colon_moves_before_joining_the_first_constraint() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where T :

                class↑
                { }
                """,
                """
                class C<T>
                    where T
                        : class
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.WhitespaceOnlyLines
        )
    ]
    public Task Fix_owned_gaps_and_detached_commas_preserves_the_authored_name_break() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where

                T


                :

                class
                  	
                ,

                System.IDisposable

                , new()↑
                { }
                """,
                """
                class C<T>
                    where
                        T
                        : class,
                            System.IDisposable,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_parts_and_commas_share_one_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where // keyword

                /* name */ T // name
                /* colon */ : // colon

                class // first constraint
                /* comma */ , // comma

                /* next */ System.IDisposable /* trailing */
                ,
                new()↑
                { }
                """,
                """
                class C<T>
                    where // keyword
                        /* name */
                        T // name
                        /* colon */
                        : // colon
                            class // first constraint
                            /* comma */
                            , // comma
                            /* next */
                            System.IDisposable /* trailing */
                            ,
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.BlockComment | TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_canonical_guarded_colon_and_comma_boundaries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C<T>
                where T
                    : /* first */
                        class // preserve separation
                        ,
                        System.IDisposable /* inline */ ,
                        new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.MultilineComment
                | TriviaKind.BlockComment
        )
    ]
    public Task Fix_multiline_boundary_comments_trigger_shape_without_moving_their_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C<T>
                    ↓where /* keyword
                 exact */ T /* name
                  exact */ : /* colon
                exact */ class /* constraint
                 exact */ , /* comma
                exact */ new()↑
                { }
                """,
                """
                class C<T>
                    where /* keyword
                 exact */
                        T /* name
                  exact */
                        : /* colon
                exact */
                            class /* constraint
                 exact */
                            , /* comma
                exact */
                            new()
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Directive | TriviaKind.DisabledText,
            Gaps = Gap.SingleBlankLine,
            Branch = ConditionalBranch.First
        )
    ]
    public Task Fix_directive_guarded_colon_and_commas_preserves_disabled_text() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                """
                class C<T>
                    ↓where

                 #pragma warning disable CS0618

                T
                #nullable enable
                :
                #if FIRST

                System.IDisposable
                #else
                 System.IComparable /* disabled */

                #endif

                ,
                #region Constructor

                new()↑
                #endregion
                { }
                """,
                """
                class C<T>
                    where
                 #pragma warning disable CS0618
                        T
                #nullable enable
                        :
                #if FIRST
                            System.IDisposable
                #else
                 System.IComparable /* disabled */

                #endif
                            ,
                #region Constructor
                            new()
                #endregion
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Directive | TriviaKind.LineComment,
            ExplicitUniqueAttribute = "Clause-owned interiors; parent section placement is established"
        )
    ]
    public Task Fix_multiline_constraint_interiors_are_opaque_even_when_their_starts_move() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            class Constructor<T>
                ↓where T : class // keep
                        ?, new // keep
                            ()↑
            { }

            class Anti<T>
                ↓where T : System.IDisposable?, allows
                            ref
                            struct↑
            { }
            """,
            """
            #nullable enable
            class Constructor<T>
                where T
                    : class // keep
                        ?,
                        new // keep
                            ()
            { }

            class Anti<T>
                where T
                    : System.IDisposable?,
                        allows
                            ref
                            struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia =
                TriviaKind.Documentation
                | TriviaKind.MultilineComment
        )
    ]
    public Task No_diagnostic_for_breaks_in_parent_owned_exterior_trivia() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            /// <summary>
            /// Exact documentation.
            /// </summary>
            class C<T>
                // section-owned start
                where T : class /* exterior
             unchanged */
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_canonical_keyword_and_default_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            #nullable enable
            class C<T, U, V, W>
                where T
                    : class?
                where U
                    : struct
                where V
                    : unmanaged
                where W
                    : notnull
            { }

            abstract class Base
            {
                public abstract void M<T>(T? value);
            }

            class Derived : Base
            {
                public override void M<T>(T? value)
                    where T
                        : default
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_around_colon_and_after_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T>
                ↓where T:class,new()↑
            { }
            """,
            """
            class C<T>
                where T : class, new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_around_colon_and_comma() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T>
                ↓where	 T  :  class  ,  new()↑
            { }
            """,
            """
            class C<T>
                where T : class, new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joinable_constraint_type_breaks_keep_clauses_on_one_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void N<T>() where T : ↓Base
                    <int>↑, new() { }

                void O<T>() where T : ↓System
                    .IDisposable↑ { }

                class Base<T> { }
            }
            """,
            """
            class C
            {
                void N<T>() where T : Base<int>, new() { }

                void O<T>() where T : System.IDisposable { }

                class Base<T> { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            ExplicitUniqueAttribute = "Type declaration host"
        )
    ]
    public Task Fix_constraint_type_arguments_in_type_declaration_place_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                ↓class K<T> where T : I
                <T
                >
                {
                }↑

                interface I<T> { }
                """,
                """
                class K<T>
                    where T
                        : I<
                            T
                        >
                {
                }

                interface I<T> { }
                """
            );
}
