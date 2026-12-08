using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Charsets;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Tests.FileEnd;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;
using AndreiShenets.CodeAnalysis.CSharp.Tests.LineEnd;
using AndreiShenets.CodeAnalysis.CSharp.Tests.UsingDirectives;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class MetadataChecks
{
    // Formatter Verify cases require metadata. Extension units and syntax-class baseline tests do not use Verify.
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
                [typeof(ConfigurationTests)] =
                    "Builder configuration, effective-settings validation, and deliberate mismatch probes.",
                [typeof(TreeAnalysisTests)] =
                    "Roslyn FilterSpan and diagnostic-selection integration; not formatter Verify cases.",
                [typeof(GapTableTests)] = "Formatting engine gap-table units, not formatter Verify cases.",
                [typeof(GapTriviaTests)] = "Formatting engine gap-trivia units, not formatter Verify cases.",
                [typeof(StagedFormatterTests)] = "Formatting engine regressions, not formatter Verify cases.",
                [typeof(FormatContextTests)] = "Formatting engine context units, not formatter Verify cases.",
                [typeof(FormatterRegistryTests)] = "Formatter registry completeness, not formatter Verify cases.",
                [typeof(UnusedUsingTests)] = "ASCA0002 removes usings; it has no layout dimensions.",
                [typeof(UnsortedUsingsTests)] = "ASCA0003 orders usings; it has no layout dimensions.",
                [typeof(FinalNewlineTests)] = "ASCA0004 checks the file end; it has no layout dimensions.",
                [typeof(CharsetTests)] = "ASCA0005 checks file encodings; it has no layout dimensions.",
                [typeof(TrailingWhitespaceTests)] = "ASCA0006 trims line ends; it has no layout dimensions.",
                [typeof(MetadataChecks)] = "The metadata gate itself."
            };

        Type[] formatterTestTypes =
            typeof(MetadataChecks).Assembly
                .GetTypes()
                .Where(
                    type =>
                        type.Namespace is not { } ns
                        || !ns.StartsWith(
                            "AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions",
                            StringComparison.Ordinal
                        )
                )
                .ToArray();

        foreach (Type type in formatterTestTypes)
        {
            if (type.Name == "BaselineTests"
                && type.Namespace is { } ns
                && ns.StartsWith("AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.", StringComparison.Ordinal)
            )
            {
                exclusions.Add(
                    type,
                    "Structural indentation baselines, not formatter Verify cases."
                );
            }
        }

        FormatterMetadataReport report = FormatterTestMetadata.Validate(formatterTestTypes, exclusions);

        Console.WriteLine(
            $"Metadata discovery: {report.ActiveTests.Count} active; "
            + $"{report.SkippedTests.Count} skipped; {report.ExcludedTests.Count} infrastructure exclusions."
        );

        if (report.ActiveTests.Count == 0)
        {
            Console.WriteLine("No active formatter cases; this scan provides no validated formatter coverage.");
        }

        await Assert
            .That(string.Join(Environment.NewLine, report.Errors))
            .IsEqualTo(string.Empty);
    }
}
