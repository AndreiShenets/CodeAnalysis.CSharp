using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class CompilationUnitSyntaxExtensions
{
    /// <summary>
    /// Places direct import and member starts at level zero while preserving root grouping and child interiors.
    /// The attribute owner retains inter-list and final-list/first-member placement; EOF trivia is untouched.
    /// </summary>
    /// <example>With default options, root boundaries alone change:
    /// <code>
    /// // Before:
    /// using System; class A { } class B { }
    /// // After:
    /// using System;
    /// class A { }
    /// class B { }
    /// // Before and After (accepted compact attribute boundary, Changed = false):
    /// [assembly: System.CLSCompliant(true)] class A { }
    /// </code></example>
    internal static (CompilationUnitSyntax Node, bool Changed) ReformatEntryStarts(
        this CompilationUnitSyntax node,
        FormattingOptions options,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        // A missing preceding token represents the file edge, retaining its authored leading gaps.
        List<SyntaxNodeOrToken> parts = [default(SyntaxToken)];
        foreach (ExternAliasDirectiveSyntax entry in node.Externs)
        {
            parts.Add(entry);
        }

        foreach (UsingDirectiveSyntax entry in node.Usings)
        {
            parts.Add(entry);
        }

        if (node.AttributeLists.Count > 0)
        {
            parts.Add(node.AttributeLists[0]);
        }
        else
        {
            foreach (MemberDeclarationSyntax entry in node.Members)
            {
                parts.Add(entry);
            }
        }

        (CompilationUnitSyntax result, bool changed) =
            node.ReformatBoundaries(parts, BoundaryLayout.Grouped(0, true), options, newLine, cancellationToken);

        if (node.AttributeLists.Count == 0)
        {
            return (result, changed);
        }

        // Start at the first member so the attribute sequence keeps its own final boundary.
        parts.Clear();
        foreach (MemberDeclarationSyntax entry in result.Members)
        {
            parts.Add(entry);
        }

        (CompilationUnitSyntax formatted, bool membersChanged) =
            result.ReformatBoundaries(parts, BoundaryLayout.Grouped(0, true), options, newLine, cancellationToken);

        return (formatted, changed || membersChanged);
    }
}
