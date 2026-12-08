using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public class FormattingOptionsExtensionsTests
{
    [Test]
    public async Task CreateEndOfLineTrivia_infers_lf_from_source()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText("// first\ninterface I { }")
                .GetRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.IsKind(SyntaxKind.EndOfLineTrivia))
            .IsTrue();

        await Assert.That(result.ToFullString()).IsEqualTo("\n");
    }

    [Test]
    public async Task CreateEndOfLineTrivia_infers_crlf_from_source()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText("// first\r\ninterface I { }")
                .GetRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.IsKind(SyntaxKind.EndOfLineTrivia))
            .IsTrue();

        await Assert.That(result.ToFullString())
            .IsEqualTo("\r\n");
    }

    [Test]
    public async Task CreateEndOfLineTrivia_infers_cr_from_source()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText("// first\rinterface I { }")
                .GetRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.IsKind(SyntaxKind.EndOfLineTrivia))
            .IsTrue();

        await Assert.That(result.ToFullString()).IsEqualTo("\r");
    }

    [Test]
    public async Task CreateEndOfLineTrivia_selects_first_ending_in_mixed_source()
    {
#pragma warning disable ASCA0001
        SyntaxNode root =
            CSharpSyntaxTree.ParseText(
                "// first\r\n" +
                "interface I { }\n" +
                "interface J { }\r" +
                "interface K { }"
            ).GetRoot();
#pragma warning restore ASCA0001

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.IsKind(SyntaxKind.EndOfLineTrivia))
            .IsTrue();

        await Assert.That(result.ToFullString())
            .IsEqualTo("\r\n");
    }

    // Escaped: a Unicode line separator inside a comment is the subject.
    [Test]
    public async Task CreateEndOfLineTrivia_ignores_unicode_line_separator_inside_comment()
    {
        SyntaxNode root =
            CSharpSyntaxTree.ParseText("/* a\u2028b */\ninterface I { }")
                .GetRoot();

        FormattingOptions options = new(120, IndentStyle.Space, 4, EndOfLine.Infer);

        SyntaxTrivia result = options.CreateEndOfLineTrivia(root, CancellationToken.None);

        await Assert.That(result.ToFullString()).IsEqualTo("\n");
    }
}
