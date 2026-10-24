using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ArgumentList;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class MetadataChecks
{
    // Suite-wide gate; the named existing cases also guard against an empty or incomplete scan.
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
            report.ActiveTests.Contains(
                typeof(LeadingTriviaTests).FullName + ".ReformatLeadingTrivia_returns_not_changed_when_no_leading_trivia"
            )
        ).IsTrue();

        await Assert.That(
            report.ActiveTests.Contains(typeof(WidthTests).FullName + ".Fix_one_above_initializer_argument_width_limit")
        ).IsTrue();

        await Assert.That(
            report.ActiveTests.Contains(typeof(WidthTests).FullName + ".No_diagnostic_at_initializer_argument_width_limit")
        ).IsTrue();
    }
}
