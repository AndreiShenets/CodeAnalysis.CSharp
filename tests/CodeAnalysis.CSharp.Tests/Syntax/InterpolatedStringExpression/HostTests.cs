using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterpolatedStringExpression;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(InterpolatedStringExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_placed_regular_verbatim_and_raw_strings_with_preserved_literal_text() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """"
            class C
            {
                void M(int count, string name)
                {
                    string regular = $"Count {count,10:N0} for { name }";

                    string verbatim =
                        $@"First line {name}
            second line at column zero {count}";

                    string raw = $"""Raw "{name}" {count}""";

                    string multilineRaw =
                        $"""
                        Name: {name}
                          Count: {count}
                        """;

                    string overlong =
                        $"Literal text that is far too long for the configured maximum line length {name} and {count} more";
                }
            }
            """"
        );

    [Test]
    [TestArea(
        typeof(InterpolatedStringExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task Fix_equals_value_moves_multiline_raw_string_opener_and_keeps_content_and_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string M(string name)
                {
                    string value ↓= $"""
                        Raw {name}
                          indented
                        """↑;

                    return value;
                }
            }
            """",
            """"
            class C
            {
                string M(string name)
                {
                    string value =
                        $"""
                        Raw {name}
                          indented
                        """;

                    return value;
                }
            }
            """"
        );

    [Test]
    [TestArea(
        typeof(InterpolatedStringExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_equals_value_moves_string_with_expanding_hole_chain_below_equals_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                string M(int[] items)
                {
                    string value ↓= $"Value {items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()} end"↑;

                    return value;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                string M(int[] items)
                {
                    string value =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First()} end";

                    return value;
                }
            }
            """
        );
}
