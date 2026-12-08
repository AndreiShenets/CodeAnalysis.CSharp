using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Finds the <c>#pragma warning</c> directives that disable or restore ASCA0001 and the regions they suppress, so
/// the formatter keeps those regions as written.
/// </summary>
internal static class FrozenSyntax
{
    /// <summary>
    /// Returns the index of the last active <c>#pragma warning restore</c> for ASCA0001 (or all warnings) in
    /// <paramref name="triviaList"/>, or <c>-1</c> when none is present.
    /// </summary>
    internal static int GetLastPragmaRestoreIndex(this SyntaxTriviaList triviaList)
    {
        for (int index = triviaList.Count - 1; index >= 0; index--)
        {
            if (IsActivePragmaWarningForRule(triviaList[index], out bool isDisable)
                && !isDisable
            )
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the index of the first active <c>#pragma warning disable</c> for ASCA0001 (or all warnings) in
    /// <paramref name="triviaList"/>, or <c>-1</c> when none is present.
    /// </summary>
    /// <example>For the leading trivia <c>"\n#pragma warning disable ASCA0001\n"</c> of a class: 1.</example>
    internal static int GetFirstPragmaDisableIndex(this SyntaxTriviaList triviaList)
    {
        for (int index = 0; index < triviaList.Count; index++)
        {
            if (IsActivePragmaWarningForRule(triviaList[index], out bool isDisable)
                && isDisable
            )
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Returns the regions where <c>#pragma warning disable</c> without codes or with ASCA0001 is in effect, from
    /// the end of the disabling directive to the start of the restoring one, or to the end of the file.
    /// </summary>
    /// <example>For <c>#pragma warning disable ASCA0001</c> / <c>class A { }</c> /
    /// <c>#pragma warning restore ASCA0001</c>: the span of <c>class A { }</c> and its line break.</example>
    internal static List<TextSpan> GetSuppressedRegions(this SyntaxNode root, CancellationToken cancellationToken)
    {
        if (!root.ContainsDirectives)
        {
            return [];
        }

        List<TextSpan> regions = [];
        int? start = null;

        foreach (SyntaxTrivia trivia in root.DescendantTrivia(static node => node.ContainsDirectives))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!IsActivePragmaWarningForRule(trivia, out bool isDisable))
            {
                continue;
            }

            if (isDisable)
            {
                start ??= trivia.FullSpan.End;
            }
            else if (start is { } regionStart)
            {
                regions.Add(TextSpan.FromBounds(regionStart, trivia.FullSpan.Start));
                start = null;
            }
        }

        if (start is { } openStart)
        {
            regions.Add(TextSpan.FromBounds(openStart, root.FullSpan.End));
        }

        return regions;
    }

    private static bool IsActivePragmaWarningForRule(SyntaxTrivia trivia, out bool isDisable)
    {
        if (
            trivia.GetStructure() is PragmaWarningDirectiveTriviaSyntax {
                IsActive: true
            } pragma
            && (
                pragma.ErrorCodes.Count == 0
                || pragma.ErrorCodes.Any(
                    static code =>
                        code is IdentifierNameSyntax {
                            Identifier.ValueText: var id
                        }
                        && id == DiagnosticRules.StructurallyHonestLayout.Id
                )
            )
        )
        {
            isDisable = pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword);

            return true;
        }

        isDisable = false;

        return false;
    }
}
