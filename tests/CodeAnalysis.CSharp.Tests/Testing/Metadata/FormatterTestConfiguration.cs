using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;
using Microsoft.CodeAnalysis.Testing.Model;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

internal static class FormatterTestConfiguration
{
    internal static async Task<FormattingOptions> ReadAsync(
        AnalyzerTest<DefaultVerifier> test,
        CancellationToken cancellationToken
    )
    {
        ConfigurationProbe probe = new(test);

        await probe.RunAsync(cancellationToken);

        return probe.Options
            ?? throw new UnreachableException("ConfigurationProbe.RunAsync should have set Options.");
    }

    // Use Roslyn's actual per-tree options after solution transforms, then the production binder.
    // The single-area schema supports uniform builder settings; other scopes fail explicitly.
    internal static async Task<FormattingOptions> ReadAsync(Project project, CancellationToken cancellationToken)
    {
        AnalyzerConfigDocument[] configurations = project.AnalyzerConfigDocuments.ToArray();

        if (configurations.Length > 1)
        {
            throw new NotSupportedException("TestArea supports at most one /0/.editorconfig with [*.cs] settings.");
        }

        foreach (AnalyzerConfigDocument configuration in configurations)
        {
            if (configuration.FilePath != "/0/.editorconfig")
            {
                throw new NotSupportedException($"Unsupported TestArea configuration path: {configuration.FilePath}");
            }

            SourceText content = await configuration.GetTextAsync(cancellationToken);

            foreach (TextLine line in content.Lines)
            {
                string text = line.ToString().Trim();

                if (text.StartsWith('[') && text != "[*.cs]")
                {
                    throw new NotSupportedException($"Unsupported TestArea configuration scope: {text}");
                }
            }
        }

        SyntaxTree?[] trees =
            await Task.WhenAll(
                project.Documents
                    .Select(
                        document => document.GetSyntaxTreeAsync(cancellationToken)
                    )
            );

        // Configuration-helper tests can inspect a builder before supplying its fixture.
        if (trees.Length == 0)
        {
            trees =
                [
                    CSharpSyntaxTree.ParseText(string.Empty, path: "/0/Test0.cs", cancellationToken: cancellationToken)
                ];
        }

        FormattingOptions[] options =
            trees
                .Where(tree => tree is not null)
                .Select(
                    tree =>
                        project.AnalyzerOptions
                            .AnalyzerConfigOptionsProvider
                            .GetOptions(tree!)
                            .ToFormattingOptions()
                )
                .Distinct()
                .ToArray();

        if (options.Length != 1)
        {
            throw new NotSupportedException(
                "TestArea requires the same effective formatting settings for every source document."
            );
        }

        return options[0];
    }

    // Reuse the testing framework's project construction instead of approximating its EditorConfig
    // resolution or replaying transforms against a hand-built solution. RunAsync disposes its workspace.
    private sealed class ConfigurationProbe(AnalyzerTest<DefaultVerifier> test)
        : CSharpAnalyzerTest<StructuralHonestyAnalyzer, DefaultVerifier>
    {
        internal FormattingOptions? Options { get; private set; }

        protected override async Task RunImplAsync(CancellationToken cancellationToken)
        {
            SolutionTransforms.AddRange(test.SolutionTransforms);

            Project project =
                await CreateProjectAsync(
                    new EvaluatedProjectState(test.TestState, test.ReferenceAssemblies),
                    [
                        .. test.TestState
                            .AdditionalProjects
                            .Values
                            .Select(state => new EvaluatedProjectState(state, test.ReferenceAssemblies))
                    ],
                    cancellationToken
                );

            Options = await ReadAsync(project, cancellationToken);
        }
    }
}
