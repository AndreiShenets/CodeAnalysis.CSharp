using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

internal static class FormatterTestMetadata
{
    internal static FormatterMetadataReport Validate(
        IEnumerable<Type> testClasses,
        IReadOnlyDictionary<Type, string>? infrastructureExclusions = null
    )
    {
        List<string> active = [];
        List<string> skipped = [];
        List<string> excluded = [];
        List<string> errors = [];
        Dictionary<object, List<string>> identities = [];

        foreach (
            Type testClass
            in testClasses.Distinct()
                .OrderBy(type => type.FullName, StringComparer.Ordinal)
        )
        {
            foreach (
                MethodInfo method
                in testClass.GetMethods()
                    .OrderBy(method => method.Name, StringComparer.Ordinal)
            )
            {
                if (!method.IsDefined(typeof(TestAttribute), inherit: true))
                {
                    continue;
                }

                string name = $"{testClass.FullName}.{method.Name}";

                if (testClass.IsDefined(typeof(SkipAttribute), inherit: true)
                    || method.IsDefined(typeof(SkipAttribute), inherit: true)
                )
                {
                    skipped.Add(name);
                    continue;
                }

                if (infrastructureExclusions?.TryGetValue(testClass, out string? reason)
                    == true
                )
                {
                    ArgumentException.ThrowIfNullOrWhiteSpace(reason);
                    excluded.Add($"{name}: {reason}");
                    continue;
                }

                active.Add(name);
                TestAreaAttribute? area = method.GetCustomAttribute<TestAreaAttribute>();

                if (area is null)
                {
                    errors.Add($"Missing TestArea: {name}");
                    continue;
                }

                if (!area.IsValid())
                {
                    errors.Add($"Invalid TestArea: {name}");
                    continue;
                }

                object identity = area.GetIdentity();

                if (!identities.TryGetValue(identity, out List<string>? names))
                {
                    names = [];
                    identities.Add(identity, names);
                }

                names.Add(name);
            }
        }

        foreach (List<string> names in identities.Values.Where(names => names.Count > 1))
        {
            errors.Add($"Same test area: {string.Join(", ", names)}");
        }

        return new FormatterMetadataReport(active, skipped, excluded, errors);
    }

    internal static Task<FormattingOptions> GetEffectiveOptionsAsync(
        AnalyzerTest<DefaultVerifier> test,
        CancellationToken cancellationToken = default
    )
        => FormatterTestConfiguration.ReadAsync(test, cancellationToken);

    internal static void ValidateCurrentCase(FormattingOptions options, AssertionKind assertion)
    {
        TestContext context =
            TestContext.Current
            ?? throw new InvalidOperationException("TestArea validation requires a running TUnit test.");

        string name =
            $"{
                context.Metadata
                    .TestDetails
                    .Class
                    .ClassType
                    .FullName
            }.{context.Metadata.TestName}";

        TestAreaAttribute area =
            context.Metadata
                .TestDetails
                .Class
                .ClassType
                .GetMethod(context.Metadata.TestName, Type.EmptyTypes)
                ?.GetCustomAttribute<TestAreaAttribute>()
            ?? throw new InvalidOperationException($"Missing TestArea: {name}");

        area.ValidateAgainst(options, assertion, name);
    }
}

internal sealed record FormatterMetadataReport(
    IReadOnlyList<string> ActiveTests,
    IReadOnlyList<string> SkippedTests,
    IReadOnlyList<string> ExcludedTests,
    IReadOnlyList<string> Errors
);
