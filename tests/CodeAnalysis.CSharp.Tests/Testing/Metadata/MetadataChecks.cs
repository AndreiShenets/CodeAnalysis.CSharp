using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class MetadataChecks
{
    // Suite-wide gate; discovery is independent of particular syntax-kind fixtures.
    [Test]
    public async Task Active_formatter_cases_have_valid_unique_metadata()
    {
        Dictionary<Type, string> exclusions =
            new()
            {
                [typeof(DiagnosticMarkupParserTests)] = "Diagnostic-markup parsing, not formatter behavior.",
                [typeof(FormattingOptionsBinderTests)] = "Shared settings binding, not formatter behavior.",
                [typeof(DiscoveryTests)] = "Metadata discovery and controlled missing/collision/skip probes.",
                [typeof(IdentityTests)] = "Attribute identity and validity contract.",
                [typeof(ConfigurationTests)] = "Builder configuration, effective-settings validation, and deliberate mismatch probes.",
                [typeof(MetadataChecks)] = "The metadata gate itself."
            };

        FormatterMetadataReport report =
            FormatterTestMetadata.Validate(typeof(MetadataChecks).Assembly.GetTypes(), exclusions);

        Console.WriteLine(
            $"Metadata discovery: {report.ActiveTests.Length} active; "
            + $"{report.SkippedTests.Length} skipped; {report.ExcludedTests.Length} infrastructure exclusions."
        );

        if (report.ActiveTests.Length == 0)
        {
            Console.WriteLine("No active formatter cases; this scan provides no validated formatter coverage.");
        }

        await Assert.That(string.Join(Environment.NewLine, report.Errors)).IsEqualTo(string.Empty);
    }
}
