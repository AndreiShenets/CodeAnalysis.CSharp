using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class MetadataChecks
{
    [Test]
    public async Task Active_formatter_cases_have_valid_unique_metadata()
    {
        Dictionary<Type, string> exclusions =
            new()
            {
                [typeof(DiagnosticMarkupParserTests)] = "Diagnostic-markup parsing, not formatter behavior.",
                [typeof(DiagnosticTestExtensionsTests)] = "Builder file-content assertions, not formatter behavior.",
                [typeof(FormattingOptionsBinderTests)] = "Shared settings binding, not formatter behavior.",
                [typeof(DiscoveryTests)] = "Metadata discovery and controlled missing/collision/skip probes.",
                [typeof(IdentityTests)] = "Attribute identity and validity contract.",
                [typeof(ConfigurationTests)] = "Effective-settings validation and deliberate mismatch probes.",
                [typeof(MetadataChecks)] = "The metadata gate itself."
            };

        FormatterMetadataReport report =
            FormatterTestMetadata.Validate(typeof(MetadataChecks).Assembly.GetTypes(), exclusions);

        Console.WriteLine(
            $"Metadata discovery: {report.ActiveTests.Length} active; "
            + $"{report.SkippedTests.Length} skipped; {report.ExcludedTests.Length} infrastructure exclusions."
        );

        await Assert.That(string.Join(Environment.NewLine, report.Errors)).IsEqualTo(string.Empty);

        await Assert.That(
            report.ActiveTests.Contains(typeof(IntegrationTests).FullName + ".Direct_operation_preserves_an_empty_argument_list")
        ).IsTrue();

        await Assert.That(
            report.ActiveTests.Contains(typeof(IntegrationTests).FullName + ".Fix_above_configured_width")
        ).IsTrue();

        await Assert.That(
            report.ActiveTests.Contains(typeof(IntegrationTests).FullName + ".No_diagnostic_at_configured_width")
        ).IsTrue();

        await Assert.That(
            report.ActiveTests.Contains(typeof(IntegrationTests).FullName + ".No_diagnostic_with_direct_RunAsync_and_a_named_source")
        ).IsTrue();
    }
}
