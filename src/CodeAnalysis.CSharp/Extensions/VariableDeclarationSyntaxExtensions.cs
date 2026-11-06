using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class VariableDeclarationSyntaxExtensions
{
    extension(VariableDeclarationSyntax node)
    {
        /// <summary>
        /// Predicts whether the last declarator's independent initializer split leaves the declaration's
        /// current line fitting, so a host can leave its header placement unchanged for that owner.
        /// Inspects only the last declarator's initializer; no layout is generated, applied or requested.
        /// </summary>
        /// <example>With a field host at baseline 1 and max_line_length = 38:
        /// <code>
        /// // Input: public static int LongMemberName = 1;
        /// // Result: true; "    public static int LongMemberName =" fits.
        /// // Input: public static int LongMemberName;
        /// // Result: false; there is no initializer reduction.
        /// </code></example>
        internal bool FitsAfterInitializerSplit(
            SyntaxNode context,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        ) =>
            node.Variables[node.Variables.Count - 1].Initializer is { } initializer
            && initializer.FitsAfterValueSplit(
                context,
                node.GetFirstToken(),
                options,
                indentCount,
                cancellationToken
            );
    }
}
