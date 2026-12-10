using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PropertyPatternClause;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SubpatternSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_clause_after_name_colon_expands_on_colon_line_and_closes_at_subpattern_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            ↓Inner: { A: 100000000, B: 200000000, C: 300000000, D: 40 }↑,
                            A: 1
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """,
            """
            class P
            {
                public int A;
                public int B;
                public int C;
                public int D;
                public P Inner;
            }

            class C
            {
                string M(P p) =>
                    p switch
                    {
                        {
                            Inner:
                            {
                                A: 100000000,
                                B: 200000000,
                                C: 300000000,
                                D: 40
                            },
                            A: 1
                        }
                            => "a",

                        _ => "b"
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(PropertyPatternClauseSyntax),
        typeof(SubpatternSyntax),
        AssertionKind.Fix,
        Trigger.CompactExpansionThreshold,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        DotnetFormatCompatibility = false
    )]
    public Task Fix_clause_after_name_colon_expands_on_colon_line_when_dotnet_format_compatibility_is_disabled() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(false)
            .VerifyAsync(
                """
                class P
                {
                    public int A;
                    public int B;
                    public int C;
                    public int D;
                    public P Inner;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                Inner: ↓{ A: 100000000, B: 200000000, C: 300000000, D: 40 }↑,
                                A: 1
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """,
                """
                class P
                {
                    public int A;
                    public int B;
                    public int C;
                    public int D;
                    public P Inner;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                Inner: {
                                    A: 100000000,
                                    B: 200000000,
                                    C: 300000000,
                                    D: 40
                                },
                                A: 1
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );
}
