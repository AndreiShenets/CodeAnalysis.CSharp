using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class PredictedArgumentBreakExtensions
{
    extension(ArgumentListSyntax originalArguments)
    {
        /// <summary>
        /// Records a host's prediction for its own direct child: when this direct argument list will be multiline
        /// after its own formatting, the preceding callee or type's line ends at this list's opener. Width checks
        /// inside that child, such as type-argument chopping, then measure only up to the opener, so value
        /// arguments chop first. Records walker state only; syntax and the host's change status are unaffected.
        /// </summary>
        /// <remarks>Ask on the original or registered argument list, never on a detached intermediate snapshot.
        /// <paramref name="preceding"/> is the host child that traversal visits next, such as the result's callee.
        /// </remarks>
        /// <example>At max_line_length = 36, the argument list of this call will chop, so the callee
        /// <c>J&lt;string&gt;</c> is recorded and its type list measures <c>J&lt;string&gt;(</c> (18 columns):
        /// <code><![CDATA[
        ///         J<string>("first", "second");
        /// ]]></code>
        /// <c>M&lt;int&gt;()</c> is never recorded: an empty argument list does not chop.</example>
        internal void RecordPredictedBreakAfter(
            SyntaxNode preceding,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (originalArguments.WillBeMultiline(options, indentationWalker, cancellationToken))
            {
                indentationWalker.RecordPredictedArgumentBreak(preceding);
            }
        }
    }
}
