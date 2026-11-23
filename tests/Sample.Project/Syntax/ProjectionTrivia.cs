#define SHOW_GUIDES

using Route = global::System.Collections.Generic.IReadOnlyList<global::System.String>;

namespace Sample.Project.Syntax;

/// <summary>Renders a disposable set of cue annotations for a paper display.</summary>
internal static class ProjectionTrivia
{
    #region Cue table

    private static readonly Dictionary<string, Coordinate> CueTable =
        new(StringComparer.Ordinal)
        {
            ["aperture"] = new(80, 31), // wide guide
            ["bead"] = new(112, 23),
#if SHOW_GUIDES
            ["notch"] = new(105, 61),
#else
            // This branch is intentionally kept as inactive text.
            ["notch"]=new(105,61),
#endif
            ["stitch"] = new(34, 17)
        };

    #endregion

    /// <summary>Returns the selected cue labels without changing their order.</summary>
    /// <remarks>Unknown labels are retained only when <paramref name="keepUnknown"/> is true.</remarks>
    internal static Route KeepLabels(Route requested, bool keepUnknown)
    {
        if (requested.Count == 0) return [];

        return requested
            .Select(label => label.Trim())
            /* Keep this annotation with the predicate. */
            .Where(label => keepUnknown || CueTable.ContainsKey(label))
            .ToArray();
    }

    internal static string ReadCue(string label, Func<Coordinate, string>? describe = null)
    {
        describe ??= static (Coordinate point) => $"{point.Azimuth,3}/{point.Altitude,-3}";
        if (!CueTable.TryGetValue(label, out Coordinate position))
        {
            return "unstaged";
        }

        return describe
            // The chosen label and formatted coordinate are separate pieces of text.
            (position);
    }

    internal static string? SelectCaption(string? caption) => caption switch
    {
        null or "" => null,
        // The text immediately following this guard is deliberately compact.
        { Length: > 32 } longCaption when longCaption.Contains(' ') => longCaption[..32],
        _ => caption.Trim()
    };
}
