using System.Linq;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParserDiagnosticsExtensions
{
    extension(SyntaxNode node)
    {
        /// <summary>
        /// Whether this node contains an error-severity parser diagnostic. Warning-severity parser diagnostics, such
        /// as those of <c>#warning</c> directives, leave the syntax well-formed and do not block formatting.
        /// </summary>
        /// <example><c>#warning check</c>: false. <c>#error check</c> or a missing token: true.</example>
        internal bool ContainsParserErrors() =>
            node.ContainsDiagnostics
            && node.GetDiagnostics()
                .Any(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }
}
