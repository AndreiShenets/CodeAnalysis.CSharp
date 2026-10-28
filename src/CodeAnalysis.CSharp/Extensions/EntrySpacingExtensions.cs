using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EntrySpacingExtensions
{
    /// <summary>
    /// Whether an entry requires surrounding blank lines between adjacent statements/declarations.
    /// Observes only the entry's kind and span, excluding exterior trivia. The caller selects
    /// adjacent entries and handles container edges and section boundaries separately.
    /// </summary>
    /// <example><code>
    /// // true, even when single-line:
    /// class C { }
    /// // true because the statement is multiline:
    /// if (ready)
    /// {
    ///     Run();
    /// }
    /// // false:
    /// Run();
    /// // false, even when multiline:
    /// using Alias =
    ///     System.String;
    /// </code></example>
    internal static bool RequiresSurroundingBlankLines(this SyntaxNode entry, CancellationToken cancellationToken) =>
        entry is not UsingDirectiveSyntax
        && (entry is ClassDeclarationSyntax || entry.HasMultilineSpan(cancellationToken));
}
