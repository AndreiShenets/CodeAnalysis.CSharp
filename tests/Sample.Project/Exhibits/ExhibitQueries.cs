using System.Runtime.CompilerServices;

namespace Sample.Project.Exhibits;

internal static class ExhibitQueries
{
    public static IEnumerable<(Projection Projection, string Caption, int Visible)> BySurface(
        IEnumerable<Exhibit> exhibits,
        IEnumerable<(Projection Projection, string Caption)> labels
    ) =>
        from Exhibit exhibit in exhibits
        join label in labels on exhibit.Projection equals label.Projection into matches
        from match in matches.DefaultIfEmpty((exhibit.Projection, Caption: "unlisted"))
        let visible = exhibit.Observations.Count(row => ProjectionRules.Accepts(exhibit.Projection, row.Position))
        where visible > 0
        group visible by new { exhibit.Projection, match.Caption } into bucket
        orderby bucket.Key.Caption ascending, bucket.Sum() descending
        select (bucket.Key.Projection, bucket.Key.Caption, bucket.Sum());

    public static async IAsyncEnumerable<Exhibit> AsStream(
        this IEnumerable<Exhibit> exhibits,
        [EnumeratorCancellation] CancellationToken cancellationToken = default
    )
    {
        foreach (Exhibit exhibit in exhibits)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return exhibit;
        }
    }

    extension(Exhibit exhibit)
    {
        public int VisibleCount => exhibit.Observations.Count(row => ProjectionRules.Accepts(exhibit.Projection, row.Position));

        public Observation? Brightest() => exhibit.Observations.MaxBy(static row => row.Brightness);

        public bool Accepts(string label) =>
            exhibit.Observations.Any(row => row.Label == label && ProjectionRules.Accepts(exhibit.Projection, row.Position));
    }

    extension<T>(IEnumerable<T> rows)
        where T : class
    {
        public TResult[] Pick<TResult>(Func<T, TResult> selector, Func<T, bool> predicate) =>
            rows.Where(predicate).Select(selector).ToArray();
    }
}
