using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class MetadataChecks
{
    // Formatter Verify cases require metadata. Extension units and per-kind walker tests do not use Verify.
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
                [typeof(MetadataChecks)] = "The metadata gate itself.",
                [typeof(SyntaxKinds.CompilationUnit.WalkerTests)] = "Structural indentation baselines, not formatter Verify cases.",
                [typeof(SyntaxKinds.AttributeList.WalkerTests)] = "Structural indentation baselines, not formatter Verify cases.",
                [typeof(SyntaxKinds.GlobalStatement.WalkerTests)] = "Wrapper indentation baselines, not formatter Verify cases.",
                [typeof(SyntaxKinds.FileScopedNamespaceDeclaration.WalkerTests)] = "Structural indentation baselines, not formatter Verify cases.",
                [typeof(SyntaxKinds.NamespaceDeclaration.WalkerTests)] = "Structural indentation baselines, not formatter Verify cases."
            };

        Type[] formatterTestTypes =
            typeof(MetadataChecks).Assembly.GetTypes()
                .Where(type =>
                    type.Namespace is not { } ns
                    || (
                        !ns.StartsWith("AndreiShenets.CodeAnalysis.CSharp.Tests.Extensions", StringComparison.Ordinal)
                        && !ns.StartsWith(
                            "AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyIndentationWalkerTests",
                            StringComparison.Ordinal
                        )
                    )
                )
                .ToArray();

        FormatterMetadataReport report = FormatterTestMetadata.Validate(formatterTestTypes, exclusions);

        Console.WriteLine(
            $"Metadata discovery: {report.ActiveTests.Count} active; "
            + $"{report.SkippedTests.Count} skipped; {report.ExcludedTests.Count} infrastructure exclusions."
        );

        if (report.ActiveTests.Count == 0)
        {
            Console.WriteLine("No active formatter cases; this scan provides no validated formatter coverage.");
        }

        await Assert.That(string.Join(Environment.NewLine, report.Errors)).IsEqualTo(string.Empty);
    }
}
