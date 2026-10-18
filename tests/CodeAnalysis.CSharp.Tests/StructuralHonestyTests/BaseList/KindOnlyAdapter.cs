using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

#pragma warning disable RS1001

// Fixtures establish a top-level declaration; only base-list-owned boundaries may change.
public sealed class BaseListOnlyAnalyzer : KindOnlyAnalyzer
{
    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        BaseListSyntax target = root.DescendantNodes().OfType<BaseListSyntax>().First();
        FormattingOptions options = config.ToFormattingOptions();
        bool leadingColon = !target.ColonToken.GetPreviousToken().Span.ConnectsOnTheSameLineWith(target.ColonToken.Span, root.SyntaxTree, cancellationToken);
        (BaseListSyntax node, bool changed) =
            target.Reformat(options, 1, leadingColon, false, options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}
