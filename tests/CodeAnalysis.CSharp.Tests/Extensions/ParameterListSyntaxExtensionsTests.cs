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
        ParameterListSyntax node =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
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
                """
            );

        ParameterListSyntax expected =
            CSharpSyntaxTree.ParseFirst<ParameterListSyntax>(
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
                """
            );

        FormattingOptions options = new(120, IndentStyle.Space, 4, null);

        (ParameterListSyntax result, bool changed) =
            node.Reformat(options, 1, false, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changed).IsTrue();
        await Assert.That(result.ToFullString()).IsEqualTo(expected.ToFullString());
        await Assert.That(result.OpenParenToken.LeadingTrivia.ToFullString()).IsEqualTo(node.OpenParenToken.LeadingTrivia.ToFullString());
        await Assert.That(result.CloseParenToken.TrailingTrivia.ToFullString()).IsEqualTo(node.CloseParenToken.TrailingTrivia.ToFullString());
        await Assert.That(result.Parameters.Select(parameter => parameter.WithoutLeadingTrivia().WithoutTrailingTrivia().ToFullString()).ToArray())
            .IsEquivalentTo(node.Parameters.Select(parameter => parameter.WithoutLeadingTrivia().WithoutTrailingTrivia().ToFullString()).ToArray());

        (_, bool changedAgain) =
            result.Reformat(options, 1, false, SyntaxFactory.EndOfLine("\n"), CancellationToken.None);

        await Assert.That(changedAgain).IsFalse();
    }
}
