using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.RefStructConstraint;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(RefStructConstraintSyntax),
            typeof(AllowsConstraintClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_and_authored_separated_struct() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class Inline<T> where T : allows ref struct { }

            class ColonLine<T>
                where T
                    : allows
                        ref
                        struct
            { }

            class OwnLine<T>
                where T
                    : System.IDisposable,
                        allows
                            ref
                            struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefStructConstraintSyntax),
            typeof(AllowsConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.MultipleBlankLines
        )
    ]
    public Task Fix_authored_struct_break_stays_aligned_with_ref_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class Gaps<T>
                where T
                    : allows
                        ↓ref


                        struct↑
            { }

            class Guarded<T>
                where T
                    : System.IDisposable,
                        allows
                            ↓ref // keep
                    struct↑
            { }
            """,
            """
            class Gaps<T>
                where T
                    : allows
                        ref
                        struct
            { }

            class Guarded<T>
                where T
                    : System.IDisposable,
                        allows
                            ref // keep
                            struct
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(RefStructConstraintSyntax),
            typeof(AllowsConstraintClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_ref_and_struct() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C<T> where T : allows ↓ref 	struct↑ { }
            """,
            """
            class C<T> where T : allows ref struct { }
            """
        );
}
