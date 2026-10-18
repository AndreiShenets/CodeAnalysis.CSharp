using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterConstraintClause;

#pragma warning disable RS1001

// Fixtures establish where at level one; delegated type interiors must remain exact.
public sealed class ClauseOnlyAnalyzer : KindOnlyAnalyzer
{
    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        TypeParameterConstraintClauseSyntax target = root.DescendantNodes().OfType<TypeParameterConstraintClauseSyntax>().First();
        FormattingOptions options = config.ToFormattingOptions();
        (TypeParameterConstraintClauseSyntax node, bool changed) =
            target.Reformat(options, 1, false, options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}
