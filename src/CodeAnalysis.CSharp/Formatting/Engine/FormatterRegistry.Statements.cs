using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterStatements(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add((BlockFormatter.Instance, [SyntaxKind.Block]));
    }
}
