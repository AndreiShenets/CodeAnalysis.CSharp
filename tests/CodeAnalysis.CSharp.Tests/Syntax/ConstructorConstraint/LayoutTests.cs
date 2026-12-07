using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorConstraint;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ConstructorConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_inline_constructor_constraint() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Attached<T> where T : new() { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_breaks_join_parentheses_without_separator_and_clause_stays_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Inline<T> where T : ↓new

                (

                )↑ { }

            class Chopped<T>
                where T
                    : class,
                        ↓new
                        (
                        )↑
            { }
            """,
            """
            class Inline<T> where T : new() { }

            class Chopped<T>
                where T
                    : class,
                        new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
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
    public Task Fix_guarded_opener_and_interior_comment_use_the_opener_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class ColonLineOpener<T>
                where T
                    : ↓new // keep

                ()↑
            { }

            class OwnLineOpener<T>
                where T
                    : class,
                        ↓new // keep
                                ()↑
            { }

            class ColonLineInterior<T>
                where T
                    : ↓new(
            // reserved

                            )↑
            { }

            class OwnLineInterior<T>
                where T
                    : class,
                        ↓new(

                    // reserved
                )↑
            { }
            """,
            """
            class ColonLineOpener<T>
                where T
                    : new // keep
                        ()
            { }

            class OwnLineOpener<T>
                where T
                    : class,
                        new // keep
                            ()
            { }

            class ColonLineInterior<T>
                where T
                    : new(
                        // reserved
                    )
            { }

            class OwnLineInterior<T>
                where T
                    : class,
                        new(
                            // reserved
                        )
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_excess_whitespace_at_keyword_and_empty_parentheses() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T> where T : ↓new 	(  )↑ { }
            """,
            """
            class C<T> where T : new() { }
            """
        );
}
