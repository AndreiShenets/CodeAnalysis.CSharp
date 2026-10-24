using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public sealed class DiscoveryTests
{
    [Test]
    public async Task Unmarked_tests_are_discovered_including_direct_operations_and_RunAsync()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace ArbitraryLocation;

                public class Cases
                {
                    [Test] public void Analyzer() { }
                    [Test] public void Fixer() { }
                    [Test] public void Direct_operation() { }
                    [Test] public void Direct_RunAsync() { }
                    public void Helper() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Length).IsEqualTo(4);
        await Assert.That(report.Errors.Length).IsEqualTo(4);
        await Assert.That(string.Join("\n", report.Errors)).Contains("ArbitraryLocation.Cases.Analyzer");
        await Assert.That(string.Join("\n", report.Errors)).Contains("ArbitraryLocation.Cases.Fixer");
        await Assert.That(string.Join("\n", report.Errors)).Contains("ArbitraryLocation.Cases.Direct_operation");
        await Assert.That(string.Join("\n", report.Errors)).Contains("ArbitraryLocation.Cases.Direct_RunAsync");
        await Assert.That(string.Join("\n", report.Errors)).Contains("Missing TestArea");
        await Assert.That(report.SkippedTests.Length).IsEqualTo(0);
        await Assert.That(report.ExcludedTests.Length).IsEqualTo(0);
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

        await Assert.That(report.ActiveTests.Length).IsEqualTo(1);
        await Assert.That(report.ActiveTests[0]).IsEqualTo("Probe.Cases.Restored");
        await Assert.That(report.Errors.Length).IsEqualTo(0);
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

        await Assert.That(report.Errors.Length).IsEqualTo(1);
        await Assert.That(report.Errors[0]).Contains("Invalid TestArea");
        await Assert.That(report.Errors[0]).Contains("Probe.Cases.Invalid");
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

        await Assert.That(report.ActiveTests.Length).IsEqualTo(2);
        await Assert.That(report.Errors.Length).IsEqualTo(1);
        await Assert.That(report.Errors[0]).Contains("Same test area");
        await Assert.That(report.Errors[0]).Contains("Probe.First.Omitted_defaults");
        await Assert.That(report.Errors[0]).Contains("Probe.Second.Explicit_defaults");
    }

    [Test]
    public async Task Different_meaningful_dimensions_do_not_collide()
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
                        WidthPosition.Below,
                        Items = ItemCount.Single
                    )]
                    public void One_entry() { }

                    [Test]
                    [TestArea(
                        typeof(ArgumentListSyntax),
                        typeof(InvocationExpressionSyntax),
                        AssertionKind.NoDiagnostic,
                        Trigger.None,
                        Layout.SingleLine,
                        ExpectedAction.NoAction,
                        WidthPosition.Below,
                        Items = ItemCount.Multiple
                    )]
                    public void Several_entries() { }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Length).IsEqualTo(2);
        await Assert.That(report.Errors.Length).IsEqualTo(0);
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

        await Assert.That(report.ActiveTests.Length).IsEqualTo(1);
        await Assert.That(report.ActiveTests[0]).IsEqualTo("Probe.Cases.Active");
        await Assert.That(report.SkippedTests.Length).IsEqualTo(1);
        await Assert.That(report.SkippedTests[0]).IsEqualTo("Probe.Cases.Skipped");
        await Assert.That(report.Errors.Length).IsEqualTo(1);
        await Assert.That(report.Errors[0]).Contains("Probe.Cases.Active");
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

        await Assert.That(report.ActiveTests.Length).IsEqualTo(0);
        await Assert.That(report.SkippedTests.Length).IsEqualTo(2);
        await Assert.That(report.Errors.Length).IsEqualTo(0);
        await Assert.That(report.ExcludedTests.Length).IsEqualTo(0);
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

        await Assert.That(report.ActiveTests.Length).IsEqualTo(1);
        await Assert.That(report.SkippedTests.Length).IsEqualTo(1);
        await Assert.That(report.Errors.Length).IsEqualTo(0);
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
                [fixture.GetType("Probe.ParserInfrastructure")!] = "Markup parsing does not execute a formatting operation."
            };

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes(), exclusions);

        await Assert.That(report.ExcludedTests.Length).IsEqualTo(1);
        await Assert.That(report.ExcludedTests[0]).Contains("Probe.ParserInfrastructure.Parses_markup");
        await Assert.That(report.ExcludedTests[0]).Contains("Markup parsing");
        await Assert.That(report.ActiveTests.Length).IsEqualTo(3);
        await Assert.That(report.Errors.Length).IsEqualTo(3);
        await Assert.That(string.Join("\n", report.Errors)).Contains("Probe.OwnershipTests.Preserves_child_interior");
        await Assert.That(string.Join("\n", report.Errors)).Contains("Probe.DiscoveryTests.Formats_supported_child");
        await Assert.That(string.Join("\n", report.Errors)).Contains("Probe.DirectTriviaOperations.Reindents_boundary");
    }

    [Test]
    public async Task Infrastructure_exclusion_without_a_reason_is_rejected()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace Probe;

                public class Cases
                {
                    [Test] public void Missing() { }
                }
                """
            );

        Dictionary<Type, string> exclusions = new() { [fixture.GetType("Probe.Cases")!] = " " };

        ArgumentException exception =
            Assert.Throws<ArgumentException>(() => FormatterTestMetadata.Validate(fixture.GetTypes(), exclusions));

        await Assert.That(exception.Message).Contains("Probe.Cases");
        await Assert.That(exception.Message).Contains("reason");
    }

    [Test]
    public async Task Fully_qualified_names_distinguish_same_named_classes()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace First
                {
                    public class Tests
                    {
                        [Test] public void Missing() { }
                    }
                }

                namespace Second
                {
                    public class Tests
                    {
                        [Test] public void Missing() { }
                    }
                }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.Errors.Length).IsEqualTo(2);
        await Assert.That(string.Join("\n", report.Errors)).Contains("First.Tests.Missing");
        await Assert.That(string.Join("\n", report.Errors)).Contains("Second.Tests.Missing");
    }

    [Test]
    public async Task Abstract_base_cases_are_counted_only_on_concrete_test_classes()
    {
        Assembly fixture =
            MetadataFixture.Compile(
                """
                using TUnit.Core;

                namespace Probe;

                public abstract class BaseCases
                {
                    [Test] public void Inherited() { }
                }

                public class ConcreteCases : BaseCases { }
                """
            );

        FormatterMetadataReport report = FormatterTestMetadata.Validate(fixture.GetTypes());

        await Assert.That(report.ActiveTests.Length).IsEqualTo(1);
        await Assert.That(report.ActiveTests[0]).IsEqualTo("Probe.ConcreteCases.Inherited");
        await Assert.That(report.Errors.Length).IsEqualTo(1);
    }
}
