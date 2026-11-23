namespace Sample.Project.Scenarios;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
internal sealed class ScenarioAttribute(string title) : Attribute
{
    public string Title { get; } = title;
    public string Group { get; init; } = "projection";
}
