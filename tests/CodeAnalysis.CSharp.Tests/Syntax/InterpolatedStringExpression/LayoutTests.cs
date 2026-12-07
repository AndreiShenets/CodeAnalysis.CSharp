using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterpolatedStringExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(InterpolatedStringExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal,
            ExplicitUniqueAttribute = "OpenerNotMoved"
        )
    ]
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

    [Test]
    [
        TestArea(
            typeof(InterpolatedStringExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal,
            ExplicitUniqueAttribute = "FirstLineStartsWithInterpolation"
        )
    ]
    public Task Fix_column_zero_raw_string_indents_first_line_starting_with_interpolation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string M(int x)
                {
                    string value =
                        ↓$"""
            {x} items
            """↑;

                    return value;
                }
            }
            """",
            """"
            class C
            {
                string M(int x)
                {
                    string value =
                        $"""
                        {x} items
                        """;

                    return value;
                }
            }
            """"
        );

    // Escaped: the opening CR and following LF belong to different tokens.
#pragma warning disable ASCA0001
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
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed,
        ExplicitUniqueAttribute = "OpeningDelimiterBoundary"
    )]
    public Task Fix_cr_lf_boundary_stays_separate_after_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        ↓$\"\"\"\r" +
            "  \n" +
            "            name: {1}\n" +
            "            \"\"\"↑;\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        $\"\"\"\r" +
            "        \n" +
            "        name: {1}\n" +
            "        \"\"\";\n" +
            "}\n"
        );
#pragma warning restore ASCA0001

    // Escaped: the final content CR and the closing delimiter's LF belong to different tokens.
#pragma warning disable ASCA0001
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
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed,
        ExplicitUniqueAttribute = "ClosingDelimiterBoundary"
    )]
    public Task Fix_cr_lf_boundary_stays_separate_before_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        ↓$\"\"\"\n" +
            "            name: {1}\r" +
            "  \n" +
            "            \"\"\"↑;\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        $\"\"\"\n" +
            "        name: {1}\r" +
            "        \n" +
            "        \"\"\";\n" +
            "}\n"
        );
#pragma warning restore ASCA0001

    [Test]
    [
        TestArea(
            typeof(InterpolatedStringExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal,
            Items = ItemCount.Empty
        )
    ]
    public Task Fix_empty_multiline_raw_interpolated_string_aligns_closer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string s =
                    ↓$"""

                        """↑;
            }
            """",
            """"
            class C
            {
                string s =
                    $"""

                    """;
            }
            """"
        );
}
