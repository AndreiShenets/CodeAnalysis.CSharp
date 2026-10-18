using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

#pragma warning disable RS1001

// Delegate fixtures establish the host; only ref-type-owned boundaries may change.
public sealed class RefTypeOnlyAnalyzer : KindOnlyAnalyzer
{
    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        RefTypeSyntax target = root.DescendantNodes().OfType<RefTypeSyntax>().First();
        FormattingOptions options = config.ToFormattingOptions();
        uint continuationIndentCount = target.Ancestors().OfType<TypeDeclarationSyntax>().Any() ? 2u : 1u;
        (RefTypeSyntax node, bool changed) =
            target.Reformat(options, continuationIndentCount, options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}
