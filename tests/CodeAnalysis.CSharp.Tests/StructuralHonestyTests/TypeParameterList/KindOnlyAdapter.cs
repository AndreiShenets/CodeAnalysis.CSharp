using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeParameterList;

#pragma warning disable RS1001

// The delegate fixtures establish the attached opener at continuation level one.
public sealed class TypeParameterListOnlyAnalyzer : KindOnlyAnalyzer
{
    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        TypeParameterListSyntax? target = root.DescendantNodes().OfType<TypeParameterListSyntax>().FirstOrDefault();
        if (target is null)
        {
            return (root, false);
        }

        FormattingOptions options = config.ToFormattingOptions();
        (TypeParameterListSyntax node, bool changed) =
            target.Reformat(options, 1, false, options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}
