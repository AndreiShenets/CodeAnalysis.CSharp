using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

internal sealed record DiagnosticMarkerOptions
{
    internal static DiagnosticMarkerOptions Default { get; } = new();

    public string StartMarker { get; }
    public string EndMarker { get; }

    public DiagnosticMarkerOptions(string startMarker = "↓", string endMarker = "↑")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startMarker);
        ArgumentException.ThrowIfNullOrWhiteSpace(endMarker);

        StartMarker = startMarker;
        EndMarker = endMarker;
    }
    // public void Deconstruct(out string startMarker, out string endMarker)
    // {
    //     startMarker = StartMarker;
    //     endMarker = EndMarker;
    // }
}

internal sealed record ExpectedDiagnosticMarker(
    string? DiagnosticId,
    TextSpan Span,
    string Text,
    FileLinePositionSpan LineSpan,
    int Order
);


internal sealed record ParsedDiagnosticMarkup(string Source, IReadOnlyList<ExpectedDiagnosticMarker> Diagnostics);


internal static class DiagnosticMarkupParser
{
    public static ParsedDiagnosticMarkup Parse(string source, DiagnosticMarkerOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        options ??= DiagnosticMarkerOptions.Default;

        List<ExpectedDiagnosticMarker> diagnostics = [];
        List<char> builder = new(source.Length);
        Stack<OpenMarker> openMarkers = [];
        int order = 0;

        for (int index = 0; index < source.Length;)
        {
            if (CheckTextHasMarkerAt(source, index, options.StartMarker))
            {
                index += options.StartMarker.Length;

                string? diagnosticId = null;
                int nextStart = source.IndexOf(options.StartMarker, index, StringComparison.Ordinal);
                int nextEnd = source.IndexOf(options.EndMarker, index, StringComparison.Ordinal);

                if (nextStart >= 0
                    && (nextEnd < 0 || nextStart < nextEnd)
                )
                {
                    diagnosticId = source[index..nextStart];
                    index = nextStart + options.StartMarker.Length;
                }

                openMarkers.Push(new OpenMarker(diagnosticId, builder.Count, order++));
                continue;
            }

            if (CheckTextHasMarkerAt(source, index, options.EndMarker))
            {
                if (openMarkers.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"Unexpected end marker '{options.EndMarker}' at index {index}."
                    );
                }

                OpenMarker openMarker = openMarkers.Pop();
                int end = builder.Count;
                index += options.EndMarker.Length;

                if (end < openMarker.Start)
                {
                    throw new InvalidOperationException("Marker parsing produced an invalid span.");
                }

                string cleanSource = new(builder.ToArray());
                SourceText sourceText = SourceText.From(cleanSource);
                TextSpan span = TextSpan.FromBounds(openMarker.Start, end);

                LinePositionSpan linePositionSpan = sourceText.Lines.GetLinePositionSpan(span);

                diagnostics.Add(
                    new ExpectedDiagnosticMarker(
                        NormalizeDiagnosticId(openMarker.DiagnosticId),
                        span,
                        sourceText.ToString(span),
                        new FileLinePositionSpan(string.Empty, linePositionSpan),
                        openMarker.Order
                    )
                );

                continue;
            }

            builder.Add(source[index]);
            index++;
        }

        if (openMarkers.Count > 0)
        {
            throw new InvalidOperationException(
                $"Missing end marker '{options.EndMarker}' for one or more marked diagnostics."
            );
        }

        return new ParsedDiagnosticMarkup(new string(builder.ToArray()), diagnostics);
    }

    private static bool CheckTextHasMarkerAt(string text, int index, string marker)
    {
        if (index + marker.Length > text.Length)
        {
            return false;
        }

        return string.CompareOrdinal(text, index, marker, 0, marker.Length)
            == 0;
    }

    private static string? NormalizeDiagnosticId(string? diagnosticId)
        => string.IsNullOrWhiteSpace(diagnosticId)
            ? null
            : diagnosticId;

    private readonly record struct OpenMarker(string? DiagnosticId, int Start, int Order);
}

