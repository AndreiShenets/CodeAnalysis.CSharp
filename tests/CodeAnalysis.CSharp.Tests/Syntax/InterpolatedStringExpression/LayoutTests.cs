using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterpolatedStringExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(InterpolatedStringExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        ExplicitUniqueAttribute = "OpenerNotMoved"
    )]
    public Task Fix_misaligned_raw_string_shifts_text_lines_and_closer_to_opener_column() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string M(string name, int count)
                {
                    string value =
                        ↓$"""
                            Name: {name}
                              Count: {count}
                            """↑;

                    return value;
                }
            }
            """",
            """"
            class C
            {
                string M(string name, int count)
                {
                    string value =
                        $"""
                        Name: {name}
                          Count: {count}
                        """;

                    return value;
                }
            }
            """"
        );
}
