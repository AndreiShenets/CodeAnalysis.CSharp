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
        Items = ItemCount.Multiple
    )]
    public Task Fix_list_baseline_follows_continued_name_and_multiline_type_closing_lines() =>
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

                public System.Collections.Generic.Dictionary<
                    string,
                    int
                > this↓[long key,
            long other]↑ => null;

                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    > this↓[short key,
            short other]↑ => null;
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

                public System.Collections.Generic.Dictionary<
                    string,
                    int
                > this[
                    long key,
                    long other
                ] => null;

                public
                    System.Collections.Generic.Dictionary<
                        string,
                        int
                    > this[
                        short key,
                        short other
                    ] => null;
            }
            """
        );
}
