using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Interpolation;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_single_line_canonical_multiline_and_formatted_interpolations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int count, string name, int[] items)
                {
                    string compact = $"{name} {count,10} {count:N0}";

                    string chopped =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First()} end";

                    string formatted =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First():N0} end";

                    string alignedFormatted =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First(),10:N0} end";

                    string guarded =
                        $"Value { // keep
                            name} end";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_expression_joins_brace_breaks_and_attaches_to_braces() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M()
                {
                    string value =
                        $"Total ↓{
                            Compute(
                                first: 1,
                                second: 2
                            )
                        }↑ end";

                    return value;
                }

                static int Compute(int first, int second) => first + second;
            }
            """,
            """
            class C
            {
                string M()
                {
                    string value =
                        $"Total {Compute(
                            first: 1,
                            second: 2
                        )} end";

                    return value;
                }

                static int Compute(int first, int second) => first + second;
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_predicted_multiline_expression_stays_attached_to_braces_alignment_and_format() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    string value =
                        $"Value {↓items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First↑()} end";

                    string aligned =
                        $"Value {↓items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First↑(),10} end";

                    string formatted =
                        $"Value {↓items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First↑():N0} end";

                    string alignedFormatted =
                        $"Value {↓items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First↑(),10:N0} end";
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                void M(int[] items)
                {
                    string value =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First()} end";

                    string aligned =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First(),10} end";

                    string formatted =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First():N0} end";

                    string alignedFormatted =
                        $"Value {items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First(),10:N0} end";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_whitespace_breaks_join_while_guarded_break_aligns() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(string name)
                {
                    string first =
                        $"Value ↓{

                                name}↑ end";

                    string second =
                        $"Value ↓{name

                                }↑ end";

                    string aligned =
                        $"Value ↓{
                            name,
                            10
                        }↑ end";

                    string comma =
                        $"Value ↓{name
                            ,10}↑ end";

                    string guardedOpen =
                        $"Value ↓{ // keep

                                name}↑ end";

                    string guardedBeforeComma =
                        $"Value ↓{name // keep

                            ,10}↑ end";

                    string guardedAfterComma =
                        $"Value ↓{name, // keep

                                10}↑ end";

                    string guardedClose =
                        $"Value ↓{name // keep

                                }↑ end";
                }
            }
            """,
            """
            class C
            {
                void M(string name)
                {
                    string first =
                        $"Value {name} end";

                    string second =
                        $"Value {name} end";

                    string aligned =
                        $"Value {name,10} end";

                    string comma =
                        $"Value {name,10} end";

                    string guardedOpen =
                        $"Value { // keep
                            name} end";

                    string guardedBeforeComma =
                        $"Value {name // keep
                            ,10} end";

                    string guardedAfterComma =
                        $"Value {name, // keep
                            10} end";

                    string guardedClose =
                        $"Value {name // keep
                        } end";
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_at_braces_alignment_and_format() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(int n) => $"↓{  	 n  ,5  :D2}↑ ↓{n  }↑";
            }
            """,
            """
            class C
            {
                string M(int n) => $"{n,5:D2} {n}";
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_for_multiline_interpolation_in_raw_string_at_content_level() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """"
            class C
            {
                string M(int a, int b)
                {
                    return $"""
                        {a
                            + b}
                        """;
                }
            }
            """"
        );

    [Test]
    [TestArea(
        typeof(InterpolationSyntax),
        typeof(InterpolatedStringExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        DotnetFormatCompatibility = false
    )]
    public Task
        Fix_multiline_interpolation_breaks_at_braces_and_alignment_comma_when_dotnet_format_compatibility_is_disabled() =>
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
                .CreateTest()
                .WithDotnetFormatCompatibility(false)
                .VerifyAsync(
                    """
                    class C
                    {
                        string M(string name, int a, int b)
                        {
                            return $"Value ↓{a
                                + b,10}↑ ↓{name
                            :N0}↑ end";
                        }
                    }
                    """,
                    """
                    class C
                    {
                        string M(string name, int a, int b)
                        {
                            return $"Value {
                                a
                                + b,
                                10
                            } {
                                name
                            :N0} end";
                        }
                    }
                    """
                );
}
