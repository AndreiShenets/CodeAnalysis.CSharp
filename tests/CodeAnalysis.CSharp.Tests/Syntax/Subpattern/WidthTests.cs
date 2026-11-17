using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Subpattern;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(SubpatternSyntax),
        typeof(PropertyPatternClauseSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 40,
        Items = ItemCount.Multiple
    )]
    public Task Fix_overlong_line_moves_pattern_below_wide_name_while_narrow_name_keeps_it() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class P
                {
                    public string N;
                    public string Description;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                ↓Description: "abcdefghijkl"↑,
                                N: "abcdefghijklmnopqrstuvw"
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """,
                """
                class P
                {
                    public string N;
                    public string Description;
                }

                class C
                {
                    string M(P p) =>
                        p switch
                        {
                            {
                                Description:
                                    "abcdefghijkl",
                                N: "abcdefghijklmnopqrstuvw"
                            }
                                => "a",

                            _ => "b"
                        };
                }
                """
            );
}
