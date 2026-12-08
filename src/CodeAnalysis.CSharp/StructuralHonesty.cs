using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    /// <summary>
    /// Returns the outermost nodes requiring layout changes with their reported spans. Each node is checked against
    /// the original text; a changed node stops its branch while siblings continue. FilterSpan prunes unrelated
    /// branches. Trees with parser errors return none.
    /// </summary>
    /// <example>
    /// With default formatting options, returns the inner namespace, not the unchanged outer namespace:
    /// <code>
    /// namespace Outer
    /// {
    ///     namespace Inner { struct S { } }
    /// }
    /// </code>
    /// </example>
    internal static List<(SyntaxNode Owner, TextSpan ReportedSpan)> AnalyzeTree(
        this SyntaxNode root,
        AnalyzerConfigOptions options,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        TextSpan? filterSpan = null
    ) =>
        StagedFormatter.Analyze(
            root,
            options.ToFormattingOptions(),
            semanticModel,
            cancellationToken,
            filterSpan
        );

    /// <summary>
    /// Returns the formatted root of the node's tree, or the original node when nothing changes. The semantic model
    /// classifies static paths.
    /// </summary>
    /// <example>
    /// Fixing the root with default formatting options:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M() { return; }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static SyntaxNode Fix(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        List<TextChange> changes =
            StagedFormatter.Format(
                node,
                options.ToFormattingOptions(),
                semanticModel,
                cancellationToken
            );

        if (changes.Count == 0)
        {
            return node;
        }

        SourceText text =
            node.SyntaxTree
                .GetText(cancellationToken)
                .WithChanges(changes);

        return node.SyntaxTree
            .WithChangedText(text)
            .GetRoot(cancellationToken);
    }
}
