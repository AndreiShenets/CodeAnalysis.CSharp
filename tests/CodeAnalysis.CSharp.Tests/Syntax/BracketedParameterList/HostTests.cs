using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.BracketedParameterList;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_detached_guarded_opener_supplies_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                public int this // key
                    ↓[string key,
            long other]↑ => 0;
            }
            """,
            """
            class C
            {
                public int this // key
                    [
                        string key,
                        long other
                    ] => 0;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(BracketedParameterListSyntax),
        typeof(IndexerDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Continued explicit-interface name line, not the indexer line, supplies the list baseline"
    )]
    public Task Fix_list_after_continued_explicit_interface_specifier_uses_name_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                int this[int i, int j] { get; }
            }

            class C : I
            {
                System.Int32
                    I.this↓[
                int i,
                int j
                ]↑ => i;
            }
            """,
            """
            interface I
            {
                int this[int i, int j] { get; }
            }

            class C : I
            {
                System.Int32
                    I.this[
                        int i,
                        int j
                    ] => i;
            }
            """
        );
}
