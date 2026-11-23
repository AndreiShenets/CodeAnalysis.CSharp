namespace Sample.Project.Scenarios;

internal static class ScenarioAssert
{
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected {expected}, found {actual}.");
        }
    }

    public static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual)
    {
        if (!expected.SequenceEqual(actual))
        {
            throw new InvalidOperationException(
                $"Expected [{string.Join(", ", expected)}], found [{string.Join(", ", actual)}]."
            );
        }
    }

    public static async Task ThrowsAsync<TException>(Func<Task> run)
        where TException : Exception
    {
        try { await run(); }
        catch (TException) { return; }

        throw new InvalidOperationException($"Expected {typeof(TException).Name}.");
    }
}
