using System;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

// Contract scaffold only. Implement after human review of the tests in issue #257.
internal static class FormatterTestMetadata
{
    internal static FormatterMetadataReport Validate(
        IEnumerable<Type> testClasses,
        IReadOnlyDictionary<Type, string>? infrastructureExclusions = null
    ) => throw new NotImplementedException("Pending human review of issue #257 tests.");

    internal static FormattingOptions GetEffectiveOptions(AnalyzerTest<DefaultVerifier> test) =>
        throw new NotImplementedException("Pending human review of issue #257 tests.");

    internal static void ValidateCurrentCase(FormattingOptions options, AssertionKind assertion) =>
        throw new NotImplementedException("Pending human review of issue #257 tests.");
}

internal sealed record FormatterMetadataReport(
    string[] ActiveTests,
    string[] SkippedTests,
    string[] ExcludedTests,
    string[] Errors
);
