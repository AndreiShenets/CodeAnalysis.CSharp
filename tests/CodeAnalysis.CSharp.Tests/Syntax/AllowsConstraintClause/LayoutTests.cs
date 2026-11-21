using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.AllowsConstraintClause;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(AllowsConstraintClauseSyntax),
        typeof(TypeParameterConstraintClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task No_diagnostic_for_inline_spaced_and_authored_separated_first_constraint()
    {
        CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier> test =
            StructuralHonestyAnalyzer.CreateTest();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        return test.VerifyAsync(
            """
            class Inline<T> where T : allows ref struct { }

            class Spaced<T> where T : allows  ref struct { }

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
    }

    [Test]
    [TestArea(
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
    )]
    public Task Fix_authored_first_constraint_break_uses_the_allows_line_baseline_plus_one_and_removes_gaps()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        return test.VerifyAsync(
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
    }

    [Test]
    [TestArea(
        typeof(AllowsConstraintClauseSyntax),
        typeof(TypeParameterConstraintClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_first_constraint_starts_its_own_line_after_allows()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest();

        test.ReferenceAssemblies = ReferenceAssemblies.Net.Net90;

        return test.VerifyAsync(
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
    }
}
