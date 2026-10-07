using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using NSubstitute;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;

public sealed class ParameterListSyntaxExtensionsTests
{
    [Test]
    public async Task Diagnostic_for_independently_analyzed_list_below_continued_method_name()
    {
        ParameterListSyntax node =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    public
                        void M(
                        int value
                    )
                    { }
                }
                """
            );

        await Assert.That(node.Analyze(Substitute.For<AnalyzerConfigOptions>(), CancellationToken.None)).IsTrue();
    }

    [Test]
    public async Task No_diagnostic_for_independently_analyzed_list_below_continued_method_name()
    {
        ParameterListSyntax node =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
                """
                class C
                {
                    public
                        void M(
                            int value
                        )
                    { }
                }
                """
            );

        await Assert.That(node.Analyze(Substitute.For<AnalyzerConfigOptions>(), CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task Reformat_preserves_parameter_interiors_and_both_parent_owned_edges()
    {
        string before =
            """
            class C
            {
                /* parent */ void M  (
            [System.Runtime.InteropServices.In] ref
             int first,
            string second = @"first

             last"
                  )  /* exterior
             unchanged */ { }
            }
            """;

        string after =
            """
            class C
            {
                /* parent */ void M  (
                    [System.Runtime.InteropServices.In] ref
             int first,
                    string second = @"first

             last"
                )  /* exterior
             unchanged */ { }
            }
            """;

        CompilationUnitSyntax root = CSharpSyntaxTree.ParseText(before).GetCompilationUnitRoot();
        ParameterListSyntax node = root.DescendantNodes().OfType<ParameterListSyntax>().Single();

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ParameterListSyntax result, bool changed) =
            node.Reformat(options, 1, false, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(root.ReplaceNode(node, result).ToFullString()).IsEqualTo(after);
        await Assert.That(changed).IsTrue();
    }
}
