using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Maps each supported <see cref="SyntaxKind"/> to its formatter singleton, indexed by kind for O(1) dispatch.
/// </summary>
internal static partial class FormatterRegistry
{
    private static readonly ISyntaxFormatter?[] Formatters = Build();

    /// <summary>Returns the formatter registered for a kind, or null for an unsupported kind.</summary>
    internal static ISyntaxFormatter? Get(SyntaxKind kind)
    {
        int index = (int)kind;

        return index < Formatters.Length ? Formatters[index] : null;
    }

    internal static ISyntaxFormatter? Get(SyntaxNode node) => Get(node.Kind());

    /// <summary>Lists every registered kind with its formatter, for completeness checks.</summary>
    internal static IEnumerable<(SyntaxKind Kind, ISyntaxFormatter Formatter)> Registrations
    {
        get
        {
            for (int index = 0; index < Formatters.Length; index++)
            {
                if (Formatters[index] is { } formatter)
                {
                    yield return ((SyntaxKind)index, formatter);
                }
            }
        }
    }

    private static ISyntaxFormatter?[] Build()
    {
        List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations = [];

        Register(registrations);

        int length = 0;

        foreach ((_, SyntaxKind[] kinds) in registrations)
        {
            foreach (SyntaxKind kind in kinds)
            {
                length = Math.Max(length, (int)kind + 1);
            }
        }

        ISyntaxFormatter?[] formatters = new ISyntaxFormatter?[length];

        foreach ((ISyntaxFormatter formatter, SyntaxKind[] kinds) in registrations)
        {
            foreach (SyntaxKind kind in kinds)
            {
                if (formatters[(int)kind] is not null)
                {
                    throw new InvalidOperationException($"{kind} is registered twice.");
                }

                formatters[(int)kind] = formatter;
            }
        }

        return formatters;
    }

    static partial void Register(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations);
}
