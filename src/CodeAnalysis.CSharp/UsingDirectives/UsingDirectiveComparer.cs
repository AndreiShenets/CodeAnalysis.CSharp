using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;

/// <summary>
/// Orders usings as the IDE does with <c>dotnet_sort_system_directives_first = true</c>: global usings first, then
/// namespaces, static usings and aliases. Names compare part by part, ignoring case, with <c>System</c> first.
/// </summary>
internal sealed class UsingDirectiveComparer
    : IComparer<UsingDirectiveSyntax>
{
    internal static UsingDirectiveComparer Instance { get; } = new();

    public int Compare(UsingDirectiveSyntax x, UsingDirectiveSyntax y)
    {
        int difference = GetGroup(x) - GetGroup(y);

        if (difference != 0)
        {
            return difference;
        }

        if (x.Alias is not null && y.Alias is not null)
        {
            return CompareText(
                x.Alias
                    .Name
                    .Identifier
                    .ValueText,
                y.Alias
                    .Name
                    .Identifier
                    .ValueText
            );
        }

        string[] xParts = GetNameParts(x);
        string[] yParts = GetNameParts(y);

        difference = IsSystem(yParts).CompareTo(IsSystem(xParts));

        for (
            int index = 0;
            difference == 0
            && index < Math.Min(xParts.Length, yParts.Length);
            index++
        )
        {
            difference = CompareText(xParts[index], yParts[index]);
        }

        return difference != 0
            ? difference
            : xParts.Length - yParts.Length;
    }

    private static int GetGroup(UsingDirectiveSyntax directive)
    {
        int group =
            directive switch
            {
                { Alias: not null } => 2,
                _ when directive.StaticKeyword.IsKind(SyntaxKind.StaticKeyword) => 1,
                _ => 0
            };

        return directive.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword)
            ? group
            : group + 3;
    }

    private static string[] GetNameParts(UsingDirectiveSyntax directive) =>
        directive.NamespaceOrType
            .DescendantTokens()
            .Select(static token => token.ValueText)
            .ToArray();

    private static bool IsSystem(string[] nameParts) => nameParts.Length > 0 && nameParts[0] == "System";

    /// <summary>
    /// Compares without culture data, so every build machine gets the same order. An underscore sorts before digits
    /// and letters, and lowercase wins a tie, as in the IDE.
    /// </summary>
    private static int CompareText(string x, string y)
    {
        for (int index = 0; index < Math.Min(x.Length, y.Length); index++)
        {
            int difference = GetRank(x[index]) - GetRank(y[index]);

            if (difference != 0)
            {
                return difference;
            }
        }

        return x.Length != y.Length
            ? x.Length - y.Length
            : string.CompareOrdinal(y, x);
    }

    private static int GetRank(char character) =>
        character == '_'
            ? 0
            : char.ToUpperInvariant(character);
}
