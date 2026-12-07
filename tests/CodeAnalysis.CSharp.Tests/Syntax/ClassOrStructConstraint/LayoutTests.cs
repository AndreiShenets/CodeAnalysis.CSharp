using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassOrStructConstraint;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ClassOrStructConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_nullable_and_keyword_only_constraints() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            #nullable enable
            class Attached<T> where T : class? { }

            class Reference<T> where T : class { }

            class Value<T> where T : struct { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassOrStructConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_question_break_joins_without_separator_and_clause_stays_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            [System.Obsolete] class A<T> where T : ↓class

                ?↑ { }

            class Chopped<T>
                where T
                    : ↓class
                        ?↑,
                        new()
            { }
            """,
            """
            #nullable enable
            [System.Obsolete] class A<T> where T : class? { }

            class Chopped<T>
                where T
                    : class?,
                        new()
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassOrStructConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_question_uses_the_keyword_line_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            class ColonLine<T>
                where T
                    : ↓class // keep

                ?↑
            { }

            class OwnLine<T>
                where T
                    : // colon
                        ↓class // keep
                                    ?↑
            { }
            """,
            """
            #nullable enable
            class ColonLine<T>
                where T
                    : class // keep
                        ?
            { }

            class OwnLine<T>
                where T
                    : // colon
                        class // keep
                            ?
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ClassOrStructConstraintSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_nullable_constraint_suffix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            class C<T> where T : ↓class 	?↑ { }
            """,
            """
            #nullable enable
            class C<T> where T : class? { }
            """
        );
}
