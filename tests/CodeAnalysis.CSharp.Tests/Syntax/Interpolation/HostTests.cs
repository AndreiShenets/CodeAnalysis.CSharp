using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Interpolation;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(InterpolationSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_string_with_predicted_multiline_interpolation_below_equals() =>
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
                        $"Value {
                            items.Where(x => x > 0)
                                .Select(x => x * 2)
                                .OrderBy(x => x)
                                .First()
                        } end";

                    return value;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(InterpolationSyntax),
            typeof(InterpolatedStringExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_verbatim_and_raw_interpolations_use_string_baseline_not_literal_line_column() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            using System.Linq;

            class C
            {
                string M(int[] items, string name)
                {
                    string verbatim =
                        $@"First {name}
            Second ↓{items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()}↑ end";

                    string raw =
                        $"""
                        Value ↓{items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()}↑ end
                        """;

                    return verbatim + raw;
                }
            }
            """",
            """"
            using System.Linq;

            class C
            {
                string M(int[] items, string name)
                {
                    string verbatim =
                        $@"First {name}
            Second {
                            items.Where(x => x > 0)
                                .Select(x => x * 2)
                                .OrderBy(x => x)
                                .First()
                        } end";

                    string raw =
                        $"""
                        Value {
                            items.Where(x => x > 0)
                                .Select(x => x * 2)
                                .OrderBy(x => x)
                                .First()
                        } end
                        """;

                    return verbatim + raw;
                }
            }
            """"
        );
}
