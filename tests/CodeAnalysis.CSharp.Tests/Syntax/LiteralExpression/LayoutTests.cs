using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.LiteralExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task No_diagnostic_for_raw_strings_aligned_with_their_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """"
            class C
            {
                string Plain =
                    """
                    first
                      nested

                    last
                    """;

                System.ReadOnlySpan<byte> Utf8 =>
                    """
                    bytes
                    """u8;

                string M(bool separated)
                {
                    if (separated)
                    {
                        return
                            """
                            value
                            """;
                    }

                    return """
                        value
                        """;
                }
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_closer_right_of_opener_shifts_closer_and_content_left() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string F =
                    ↓"""
                            first
                              nested

                            last
                            """↑;
            }
            """",
            """"
            class C
            {
                string F =
                    """
                    first
                      nested

                    last
                    """;
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal,
            ExplicitUniqueAttribute = "CloserLeftOfOpener"
        )
    ]
    public Task Fix_closer_left_of_opener_shifts_closer_and_content_right() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            namespace N
            {
                class C
                {
                    string F =
                        ↓"""
            first
              nested
            """↑;
                }
            }
            """",
            """"
            namespace N
            {
                class C
                {
                    string F =
                        """
                        first
                          nested
                        """;
                }
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(ReturnStatementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_opener_after_code_aligns_closer_one_level_past_line_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                string M()
                {
                    return ↓"""
                            a
                            """↑;
                }
            }
            """",
            """"
            class C
            {
                string M()
                {
                    return """
                        a
                        """;
                }
            }
            """"
        );

    [Test]
    [
        TestArea(
            typeof(LiteralExpressionSyntax),
            typeof(ArrowExpressionClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_utf8_raw_string_aligns_closer_and_content_with_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """"
            class C
            {
                System.ReadOnlySpan<byte> Utf8 =>
                    ↓"""
                        bytes
                        """u8↑;
            }
            """",
            """"
            class C
            {
                System.ReadOnlySpan<byte> Utf8 =>
                    """
                    bytes
                    """u8;
            }
            """"
        );

    // Escaped: whitespace-only content lines are the subject. A line shorter than the old closer
    // indentation decodes as empty and becomes empty; a longer one keeps its excess whitespace.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.WhitespaceOnlyLines
    )]
    public Task Fix_shift_keeps_decoded_whitespace_only_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        ↓\"\"\"\n" +
            "            first\n" +
            "  \n" +
            "                \n" +
            "            last\n" +
            "            \"\"\"↑;\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        \"\"\"\n" +
            "        first\n" +
            "\n" +
            "            \n" +
            "        last\n" +
            "        \"\"\";\n" +
            "}\n"
        );
#pragma warning restore ASCA0001

    // Escaped: exact content line endings are the subject; they are part of the value.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_shift_keeps_content_line_endings() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\r\n" +
            "{\r\n" +
            "    string F =\r\n" +
            "        ↓\"\"\"\r\n" +
            "            first\n" +
            "            second\r\n" +
            "            \"\"\"↑;\r\n" +
            "}\r\n",
            "class C\r\n" +
            "{\r\n" +
            "    string F =\r\n" +
            "        \"\"\"\r\n" +
            "        first\n" +
            "        second\r\n" +
            "        \"\"\";\r\n" +
            "}\r\n"
        );
#pragma warning restore ASCA0001

    // Escaped: without whitespace between them, the bare CR and LF become one CRLF.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task Fix_cr_lf_boundary_stays_separate_inside_literal() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        ↓\"\"\"\n" +
            "            first\r" +
            "  \n" +
            "            last\n" +
            "            \"\"\"↑;\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        \"\"\"\n" +
            "        first\r" +
            "        \n" +
            "        last\n" +
            "        \"\"\";\n" +
            "}\n"
        );
#pragma warning restore ASCA0001

    // At column zero there is no whitespace prefix the compiler can strip to keep the breaks apart.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(MemberAccessExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        Gaps = Gap.WhitespaceOnlyLines,
        InputEndOfLine = InputLineEnding.Mixed
    )]
    public Task No_diagnostic_when_cr_lf_boundary_cannot_survive_zero_indent() =>
        StructuralHonestyAnalyzer.CreateTest()
            .AsConsoleApplication()
            .VerifyAsync(
                "\"\"\"\n" +
                "    first\r" +
                "  \n" +
                "    last\n" +
                "    \"\"\".ToString();\n"
            );
#pragma warning restore ASCA0001

    // Escaped: tab indentation is the subject. The closer's old indentation is replaced on every
    // line, so a tab prefix becomes the configured spaces without changing the value.
#pragma warning disable ASCA0001
    [Test]
    [TestArea(
        typeof(LiteralExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal,
        ExplicitUniqueAttribute = "TabCloserIndentation"
    )]
    public Task Fix_shift_replaces_tab_closer_indentation_on_every_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        ↓\"\"\"\n" +
            "\tfirst\n" +
            "\t  nested\n" +
            "\t\"\"\"↑;\n" +
            "}\n",
            "class C\n" +
            "{\n" +
            "    string F =\n" +
            "        \"\"\"\n" +
            "        first\n" +
            "          nested\n" +
            "        \"\"\";\n" +
            "}\n"
        );
#pragma warning restore ASCA0001
}
