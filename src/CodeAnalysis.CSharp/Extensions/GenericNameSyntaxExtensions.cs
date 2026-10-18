using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class GenericNameSyntaxExtensions
{
    extension(GenericNameSyntax node)
    {
        /// <summary>Joins only a whitespace-separated identifier/opener; guarded trivia and list interiors stay exact.</summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// Tuple
        ///     <int> value;
        /// // After:
        /// Tuple<int> value;
        /// // Before and After (Changed = false):
        /// Tuple // guard
        ///     <int> value;
        /// ]]></code></example>
        internal (GenericNameSyntax Node, bool Changed) JoinTypeArgumentList(CancellationToken cancellationToken)
        {
            (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool joined) =
                node.Identifier.JoinWhitespaceOnlyBoundary(node.TypeArgumentList, default, cancellationToken);

            return joined
                ? (node.WithIdentifier(node.Identifier.WithTrailingTrivia(trailing))
                    .WithTypeArgumentList(node.TypeArgumentList.WithLeadingTrivia(leading)), true)
                : (node, false);
        }

        /// <summary>
        /// Joins a whitespace-separated identifier/opener with no space, otherwise normalizes
        /// that guarded boundary one level beyond the supplied name start.
        /// Preserves whole-name placement, inline spacing, the list interior, and exterior trivia.
        /// </summary>
        /// <remarks>
        /// Comments, directives, and disabled text prevent joining. Shared comment placement can
        /// separate the opener from a multiline guard's final line. Child owners reconcile the
        /// list's actual baseline after attachment changes; no descendant lines shift as a unit.
        /// </remarks>
        /// <example>
        /// With default options and nameIndentCount = 1, applying only name-owned attachment:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     System.Tuple
        ///         <int> value;
        /// }
        /// // After (Changed = true):
        /// class C
        /// {
        ///     System.Tuple<int> value;
        /// }
        /// // Before:
        /// class C
        /// {
        ///     System.Tuple // guarded
        /// <int> value;
        /// }
        /// // After (Changed = true; the comment prevents joining):
        /// class C
        /// {
        ///     System.Tuple // guarded
        ///         <int> value;
        /// }
        /// // Before and After (Changed = false; the protected opener is already placed):
        /// class C
        /// {
        ///     System.Tuple // guarded
        ///         <int> value;
        /// }
        /// ]]></code>
        /// </example>
        internal (GenericNameSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint nameIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (GenericNameSyntax joinedNode, bool joined) = node.JoinTypeArgumentList(cancellationToken);

            if (joined)
            {
                return (joinedNode, true);
            }

            return node.ReformatBoundaries(
                [node.Identifier, node.TypeArgumentList],
                BoundaryLayout.Structural(nameIndentCount + 1, breakRequired: false),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
