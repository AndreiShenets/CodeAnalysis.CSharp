using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FieldDeclaration;

public partial class HostTests
{
    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_child_block_expansion_makes_attributed_lambda_and_field_multiline_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    [System.Obsolete] System.Func<int> f = [System.Obsolete] () => ↓{ return 0; }↑;
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => {
                        return 0;
                    };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.BlockComment | TriviaKind.Literal,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_field_initializer_literal_splits_sequence_preserving_contents() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] /* compatibility */ [System.NonSerialized] string value = @"first

                  last";↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete] /* compatibility */
                    [System.NonSerialized]
                    string value = @"first

                  last";
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_host_comment_splits_sequence_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete][System.NonSerialized] int /* explanation
                  exact */ value;↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    [System.NonSerialized]
                    int /* explanation
                  exact */ value;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FieldDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Preformatted attributed-lambda body makes its field multiline"
    )]
    public Task Fix_preformatted_lambda_body_makes_field_attribute_separate() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    ↓[System.Obsolete] System.Func<int> f = [System.Obsolete]
                    () => {
                        return 0;
                    };↑
                }
                """,
                """
                class C
                {
                    [System.Obsolete]
                    System.Func<int> f = [System.Obsolete]
                    () => {
                        return 0;
                    };
                }
                """
            );
}
