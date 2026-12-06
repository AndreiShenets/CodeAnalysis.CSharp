using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

/// <summary>Engine-level regressions that a literal Verify fixture cannot express.</summary>
public class StagedFormatterTests
{
    [Test]
    public async Task Very_long_binary_pattern_formats_without_stack_overflow()
    {
        string source = "class C { bool M(int x) => x is " + string.Join(" or ", Enumerable.Range(0, 5_000)) + "; }";
        SyntaxTree tree = CSharpSyntaxTree.ParseText(source);

        List<TextChange> changes =
            StagedFormatter.Format(
                tree.GetRoot(),
                new FormattingOptions(120, IndentStyle.Space, 4, EndOfLine.Lf),
                TestSemanticModels.Create(tree),
                CancellationToken.None
            );

        string actual = SourceText.From(source).WithChanges(changes).ToString();

        await Assert.That(actual).EndsWith("            or 4999;\n}");
    }
}
