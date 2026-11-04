using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassDeclaration;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Authored final attribute boundary separates the whole sequence on a compact host"
    )]
    public Task Fix_class_sequence() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)]
                class C { }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Preformatted multiline body, not an authored attribute boundary, separates the sequence"
    )]
    public Task Fix_multiline_class_body_splits_whole_sequence_without_moving_body() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.Serializable] class C
                {
                    int field;
                }↑
                """,
                """
                [System.Obsolete]
                [System.Serializable]
                class C
                {
                    int field;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(ClassDeclarationSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.MultipleBlankLines,
        Trivia = TriviaKind.Documentation | TriviaKind.MultilineComment | TriviaKind.LineComment
    )]
    public Task Fix_preserves_exterior_grouping_and_comment_ownership() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                /// <summary>Exterior documentation.</summary>
                ↓[System.Obsolete] /* attached
                 exact */ [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                   class C { }↑


                class Neighbor { }
                """,
                """
                /// <summary>Exterior documentation.</summary>
                [System.Obsolete] /* attached
                 exact */
                [System.CLSCompliant(false)]


                // next list
                [System.Serializable] // serialization

                // declaration
                class C { }


                class Neighbor { }
                """
            );
}
