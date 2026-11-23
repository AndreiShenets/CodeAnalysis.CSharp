namespace Sample.Project.Syntax;

internal sealed class ProjectionLease : IDisposable
{
    private readonly Action<string> _trace;
    private readonly string _label;
    private bool _closed;

    public ProjectionLease(string label) : this(label, static _ => { }) { }

    public ProjectionLease(string label, Action<string> trace)
    {
        _label = label;
        _trace = trace;
    }

    ~ProjectionLease() { _closed = true; }

    public void Show(string message)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        _trace($"{_label}: {message}");
    }

    public void Dispose()
    {
        _closed = true;
        GC.SuppressFinalize(this);
    }
}
