using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

// Escaped: the line-ending characters are the subject of these tests.
public class RawStringExtensionsTests
{
    [Test]
    public async Task ReplaceRawStringIndentation_empties_whitespace_only_line_between_line_feeds()
    {
#pragma warning disable ASCA0001
        string literal =
            ParseLiteral(
                "\"\"\"\n" +
                "        first\n" +
                "  \n" +
                "        last\n" +
                "        \"\"\""
            );
#pragma warning restore ASCA0001

        string? result =
            literal.ReplaceRawStringIndentation(
                null,
                null,
                literal.GetLastLineIndentation(),
                "    ",
                CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert.That(result).IsEqualTo(
            "\"\"\"\n" +
            "    first\n" +
            "\n" +
            "    last\n" +
            "    \"\"\""
        );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_between_bare_cr_and_lf()
    {
#pragma warning disable ASCA0001
        string literal =
            ParseLiteral(
                "\"\"\"\n" +
                "        first\r" +
                "  \n" +
                "        last\n" +
                "        \"\"\""
            );
#pragma warning restore ASCA0001

        string? result =
            literal.ReplaceRawStringIndentation(
                null,
                null,
                literal.GetLastLineIndentation(),
                "    ",
                CancellationToken.None
            );

#pragma warning disable ASCA0001
        await Assert.That(result).IsEqualTo(
            "\"\"\"\n" +
            "    first\r" +
            "    \n" +
            "    last\n" +
            "    \"\"\""
        );
#pragma warning restore ASCA0001
    }

    [Test]
    public async Task ReplaceRawStringIndentation_returns_null_when_bare_cr_and_lf_would_join_at_zero_indentation()
    {
#pragma warning disable ASCA0001
        string literal =
            ParseLiteral(
                "\"\"\"\n" +
                "    first\r" +
                "  \n" +
                "    last\n" +
                "    \"\"\""
            );
#pragma warning restore ASCA0001

        string? result =
            literal.ReplaceRawStringIndentation(
                null,
                null,
                literal.GetLastLineIndentation(),
                string.Empty,
                CancellationToken.None
            );

        await Assert.That(result).IsNull();
    }

    // The opener token ends with the bare CR; the first text segment starts with the LF's line.
    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_after_bare_cr_in_opener()
    {
#pragma warning disable ASCA0001
        InterpolatedStringExpressionSyntax node =
            ParseInterpolated(
                "$\"\"\"\r" +
                "  \n" +
                "        name: {1}\n" +
                "        \"\"\""
            );
#pragma warning restore ASCA0001

        string startText = node.StringStartToken.Text;
        string text = ((InterpolatedStringTextSyntax)node.Contents[0]).TextToken.Text;

        string? result =
            text.ReplaceRawStringIndentation(
                startText[^1],
                '{',
                node.StringEndToken
                    .Text
                    .GetLastLineIndentation(),
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("    \n    name: ");
    }

    // The last text segment ends with the bare CR's line; the closer token starts with the LF.
    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_before_lf_in_closer()
    {
#pragma warning disable ASCA0001
        InterpolatedStringExpressionSyntax node =
            ParseInterpolated(
                "$\"\"\"\n" +
                "        name: {1}\r" +
                "  \n" +
                "        \"\"\""
            );
#pragma warning restore ASCA0001

        string endText = node.StringEndToken.Text;
        string text = ((InterpolatedStringTextSyntax)node.Contents[^1]).TextToken.Text;

        string? result =
            text.ReplaceRawStringIndentation(
                null,
                endText[0],
                endText.GetLastLineIndentation(),
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("\r    ");
    }

    private static string ParseLiteral(string source) =>
        ((LiteralExpressionSyntax)SyntaxFactory.ParseExpression(source))
            .Token
            .Text;

    private static InterpolatedStringExpressionSyntax ParseInterpolated(string source) =>
        (InterpolatedStringExpressionSyntax)SyntaxFactory.ParseExpression(source);
}
