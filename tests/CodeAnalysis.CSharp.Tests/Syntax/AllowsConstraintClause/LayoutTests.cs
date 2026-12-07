using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AllowsConstraintClause;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(AllowsConstraintClauseSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_separated_first_constraint() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Inline<T> where T : allows ref struct { }

            class ColonLine<T>
                where T
                    : allows
                        ref struct
            { }

            class OwnLine<T>
                where T
                    : System.IDisposable,
                        allows
                            ref struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AllowsConstraintClauseSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_first_constraint_break_uses_the_allows_line_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class ColonLine<T>
                where T
                    : ↓allows


                ref struct↑
            { }

            class OwnLine<T>
                where T
                    : System.IDisposable,
                        ↓allows // keep

                    ref struct↑
            { }
            """,
            """
            class ColonLine<T>
                where T
                    : allows
                        ref struct
            { }

            class OwnLine<T>
                where T
                    : System.IDisposable,
                        allows // keep
                            ref struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AllowsConstraintClauseSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_multiline_first_constraint_starts_its_own_line_after_allows() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T>
                where T
                    : ↓allows ref

                        struct↑
            { }
            """,
            """
            class C<T>
                where T
                    : allows
                        ref
                        struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(AllowsConstraintClauseSyntax),
            typeof(TypeParameterConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_after_allows_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T> where T : ↓allows	 ref struct↑ { }
            """,
            """
            class C<T> where T : allows ref struct { }
            """
        );
}
