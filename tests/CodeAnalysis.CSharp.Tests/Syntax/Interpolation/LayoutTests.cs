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
                    string compact = $"{name} {count,10} {count:N0} { name }";

                    string chopped =
                        $"Value {
                            items.Where(x => x > 0)
                                .Select(x => x * 2)
                                .OrderBy(x => x)
                                .First()
                        } end";

                    string authored =
                        $"Value {
                            name
                        } end";

                    string aligned =
                        $"Value {
                            name,10
                        } end";

                    string formatted =
                        $"Value {
                            count:N0} end";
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
    public Task Fix_multiline_expression_starts_after_open_brace_and_close_brace_uses_string_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M()
                {
                    string value =
                        $"Total ↓{Compute(
                            first: 1,
                            second: 2
                        )}↑ end";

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
                        $"Total {
                            Compute(
                                first: 1,
                                second: 2
                            )
                        } end";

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
    public Task Fix_predicted_multiline_expression_expands_interpolation_and_alignment_stays_after_expression() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                string M(int[] items)
                {
                    string value =
                        $"Value ↓{items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()}↑ end";

                    string aligned =
                        $"Value ↓{items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First(),10}↑ end";

                    return value + aligned;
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

                    string aligned =
                        $"Value {
                            items.Where(x => x > 0)
                                .Select(x => x * 2)
                                .OrderBy(x => x)
                                .First(),10
                        } end";

                    return value + aligned;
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
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_authored_break_at_either_boundary_takes_canonical_shape_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                string M(string name)
                {
                    string first =
                        $"Value ↓{

                                name}↑ end";

                    string second =
                        $"Value ↓{name

                                }↑ end";

                    return first + second;
                }
            }
            """,
            """
            class C
            {
                string M(string name)
                {
                    string first =
                        $"Value {
                            name
                        } end";

                    string second =
                        $"Value {
                            name
                        } end";

                    return first + second;
                }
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
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_format_clause_keeps_interpolation_layout_while_expression_expands() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                string M(int[] items)
                {
                    string value =
                        $"Value {↓items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First↑():N0} end";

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
                            .First():N0} end";

                    return value;
                }
            }
            """
        );
}
