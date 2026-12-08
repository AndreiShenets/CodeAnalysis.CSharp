using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class DiscoveryTests
{
    [Test]
    public async Task Unmarked_test_methods_require_metadata()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace ArbitraryLocation;

                public class Cases
                {
                    [Test] public void Missing() { }
                    public void Helper() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(1);
        await Assert.That(report.Errors.Count).IsEqualTo(1);

        await Assert.That(string.Join("\n", report.Errors))
            .Contains("ArbitraryLocation.Cases.Missing");

        await Assert.That(string.Join("\n", report.Errors))
            .Contains("Missing TestArea");

        await Assert.That(report.SkippedTests.Count)
            .IsEqualTo(0);

        await Assert.That(report.ExcludedTests.Count)
            .IsEqualTo(0);
    }

    [Test]
    public async Task Missing_metadata_probe_passes_after_metadata_is_restored()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;
                using Microsoft.CodeAnalysis.CSharp.Syntax;
                using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

                namespace Probe;

                public class Cases
                {
                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below
                    )]
                    public void Restored() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(1);

        await Assert.That(report.ActiveTests[0])
            .IsEqualTo("Probe.Cases.Restored");

        await Assert.That(report.Errors.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Invalid_metadata_names_the_offending_test()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;
                using Microsoft.CodeAnalysis.CSharp.Syntax;
                using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

                namespace Probe;

                public class Cases
                {
                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.Unspecified,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below
                    )]
                    public void Invalid() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.Errors.Count).IsEqualTo(1);

        await Assert.That(report.Errors[0])
            .Contains("Invalid TestArea");

        await Assert.That(report.Errors[0])
            .Contains("Probe.Cases.Invalid");
    }

    [Test]
    public async Task Explicit_defaults_collide_with_omitted_defaults_and_name_both_tests()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;
                using Microsoft.CodeAnalysis.CSharp.Syntax;
                using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

                namespace Probe;

                public class First
                {
                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below
                    )]
                    public void Omitted_defaults() { }
                }

                public class Second
                {
                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below,
                        MaxLineLength = 120,
                        IndentSize = 4,
                        IndentStyle = Indentation.Space,
                        EndOfLine = LineEnding.Infer
                    )]
                    public void Explicit_defaults() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(2);
        await Assert.That(report.Errors.Count).IsEqualTo(1);

        await Assert.That(report.Errors[0])
            .Contains("Same test area");

        await Assert.That(report.Errors[0])
            .Contains("Probe.First.Omitted_defaults");

        await Assert.That(report.Errors[0])
            .Contains("Probe.Second.Explicit_defaults");
    }

    [Test]
    public async Task Identical_explicit_unique_attributes_still_collide_and_name_both_tests()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;
                using Microsoft.CodeAnalysis.CSharp.Syntax;
                using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

                namespace Probe;

                public class Cases
                {
                    [Test]
                    [TestArea(
                        typeof(CompilationUnitSyntax),
                        typeof(CompilationUnitSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.Multiline,
                        ExpectedAction.NoAction,
                        WidthPosition.NotRelevant,
                        // Controlled duplicate of one generated-code recognition variant.
                        ExplicitUniqueAttribute = "Generated header"
                    )]
                    public void First() { }

                    [Test]
                    [TestArea(
                        typeof(CompilationUnitSyntax),
                        typeof(CompilationUnitSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.Multiline,
                        ExpectedAction.NoAction,
                        WidthPosition.NotRelevant,
                        // Reusing the same variant must not bypass collision detection.
                        ExplicitUniqueAttribute = "Generated header"
                    )]
                    public void Second() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(2);
        await Assert.That(report.Errors.Count).IsEqualTo(1);

        await Assert.That(report.Errors[0])
            .Contains("Same test area");

        await Assert.That(report.Errors[0])
            .Contains("Probe.Cases.First");

        await Assert.That(report.Errors[0])
            .Contains("Probe.Cases.Second");
    }

    [Test]
    public async Task Method_skip_is_reported_separately_and_does_not_require_metadata()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace Probe;

                public class Cases
                {
                    [Test]
                    [Skip("Controlled skip fixture for issue #257.")]
                    public void Skipped() { }

                    [Test] public void Active() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(1);

        await Assert.That(report.ActiveTests[0])
            .IsEqualTo("Probe.Cases.Active");

        await Assert.That(report.SkippedTests.Count)
            .IsEqualTo(1);

        await Assert.That(report.SkippedTests[0])
            .IsEqualTo("Probe.Cases.Skipped");

        await Assert.That(report.Errors.Count).IsEqualTo(1);

        await Assert.That(report.Errors[0])
            .Contains("Probe.Cases.Active");
    }

    [Test]
    public async Task Class_skip_on_another_partial_declaration_excludes_all_its_cases()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace Probe;

                [Skip("Controlled class skip fixture for issue #257.")]
                public partial class Cases { }

                public partial class Cases
                {
                    [Test] public void First() { }
                    [Test] public void Second() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(0);

        await Assert.That(report.SkippedTests.Count)
            .IsEqualTo(2);

        await Assert.That(report.Errors.Count).IsEqualTo(0);

        await Assert.That(report.ExcludedTests.Count)
            .IsEqualTo(0);
    }

    [Test]
    public async Task Skipped_duplicate_does_not_collide_with_an_active_case()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;
                using Microsoft.CodeAnalysis.CSharp.Syntax;
                using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

                namespace Probe;

                public class Cases
                {
                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below
                    )]
                    public void Active() { }

                    [Test]
                    [Skip("Controlled collision fixture for issue #257.")]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below
                    )]
                    public void Skipped() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Count).IsEqualTo(1);

        await Assert.That(report.SkippedTests.Count)
            .IsEqualTo(1);

        await Assert.That(report.Errors.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Infrastructure_exclusion_is_exact_and_has_an_explicit_reason()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace Probe;

                public class ParserInfrastructure
                {
                    [Test] public void Parses_markup() { }
                }

                public class OwnershipTests
                {
                    [Test] public void Preserves_child_interior() { }
                }

                public class DiscoveryTests
                {
                    [Test] public void Formats_supported_child() { }
                }

                public class DirectTriviaOperations
                {
                    [Test] public void Reindents_boundary() { }
                }
                """
            );

        Dictionary<Type, string> exclusions =
            new()
            {
                [fixture.GetType("Probe.ParserInfrastructure")!] =
                    "Markup parsing does not execute a formatting operation."
            };

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes(), exclusions);

        await Assert.That(report.ExcludedTests.Count)
            .IsEqualTo(1);

        await Assert.That(report.ExcludedTests[0])
            .Contains("Probe.ParserInfrastructure.Parses_markup");

        await Assert.That(report.ExcludedTests[0])
            .Contains("Markup parsing");

        await Assert.That(report.ActiveTests.Count).IsEqualTo(3);
        await Assert.That(report.Errors.Count).IsEqualTo(3);

        await Assert.That(string.Join("\n", report.Errors))
            .Contains("Probe.OwnershipTests.Preserves_child_interior");

        await Assert.That(string.Join("\n", report.Errors))
            .Contains("Probe.DiscoveryTests.Formats_supported_child");

        await Assert.That(string.Join("\n", report.Errors))
            .Contains("Probe.DirectTriviaOperations.Reindents_boundary");
    }
}
