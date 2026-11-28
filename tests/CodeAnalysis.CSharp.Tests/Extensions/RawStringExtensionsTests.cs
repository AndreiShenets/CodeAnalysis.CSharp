using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

// Escaped: the line-ending characters are the subject of these tests.
public class RawStringExtensionsTests
{
    [Test]
    public async Task ReplaceRawStringIndentation_empties_whitespace_only_line_between_line_feeds()
    {
        string? result =
            "        first\n  \n        last\n".ReplaceRawStringIndentation(
                '\n',
                null,
                "        ",
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("    first\n\n    last\n");
    }

    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_between_bare_cr_and_lf()
    {
        string? result =
            "        first\r  \n        last\n".ReplaceRawStringIndentation(
                '\n',
                null,
                "        ",
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("    first\r    \n    last\n");
    }

    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_after_preceding_bare_cr()
    {
        string? result =
            "  \n        name: ".ReplaceRawStringIndentation(
                '\r',
                '{',
                "        ",
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("    \n    name: ");
    }

    [Test]
    public async Task ReplaceRawStringIndentation_keeps_new_indentation_before_following_lf()
    {
        string? result =
            "        last\r  ".ReplaceRawStringIndentation(
                '\n',
                '\n',
                "        ",
                "    ",
                CancellationToken.None
            );

        await Assert.That(result).IsEqualTo("    last\r    ");
    }

    [Test]
    public async Task ReplaceRawStringIndentation_returns_null_when_bare_cr_and_lf_would_join_at_zero_indentation()
    {
        string? result =
            "    first\r  \n    last\n".ReplaceRawStringIndentation(
                '\n',
                null,
                "    ",
                string.Empty,
                CancellationToken.None
            );

        await Assert.That(result).IsNull();
    }
}
