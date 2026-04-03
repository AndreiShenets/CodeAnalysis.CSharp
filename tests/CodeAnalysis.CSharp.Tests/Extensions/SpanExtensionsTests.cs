using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class SpanExtensionsTests
{
    [Test]
    public async Task IsMultiline_returns_false_when_syntax_tree_is_null()
    {
        await Assert.That(new TextSpan(0, 1).IsMultiline(null, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMultiline_returns_false_for_single_line_span()
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText("class C { }");

        await Assert.That((await tree.GetRootAsync()).Span.IsMultiline(tree, CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task IsMultiline_returns_true_for_span_crossing_multiple_lines()
    {
        SyntaxTree tree =
            CSharpSyntaxTree.ParseText(
                """
                class C
                {
                }
                """
            );

        await Assert.That((await tree.GetRootAsync()).Span.IsMultiline(tree, CancellationToken.None)).IsTrue();
    }
}
