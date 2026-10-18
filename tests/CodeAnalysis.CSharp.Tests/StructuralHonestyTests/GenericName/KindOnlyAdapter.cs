using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.TypeArgumentList;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.GenericName;

// Test-only adapters are instantiated by the framework, not discovered as compiler extensions.
#pragma warning disable RS1001

public class NameOnlyAnalyzer : KindOnlyAnalyzer
{
    protected virtual uint NameIndentCount => 1;
    protected virtual int TargetIndex => 0;

    internal override (SyntaxNode Node, bool Changed) Reformat(SyntaxNode root, AnalyzerConfigOptions config, CancellationToken cancellationToken)
    {
        GenericNameSyntax target = root.DescendantNodes().OfType<GenericNameSyntax>().ElementAt(TargetIndex);
        FormattingOptions options = config.ToFormattingOptions();
        (GenericNameSyntax node, bool changed) =
            target.Reformat(options, NameIndentCount, options.CreateEndOfLineTrivia(root, cancellationToken), cancellationToken);

        return (changed ? root.ReplaceNode(target, node) : root, changed);
    }
}

public sealed class ContinuedNameOnlyAnalyzer : NameOnlyAnalyzer
{
    protected override uint NameIndentCount => 2;
}

public sealed class NestedNameOnlyAnalyzer : NameOnlyAnalyzer
{
    protected override uint NameIndentCount => 2;
    protected override int TargetIndex => 1;
}
