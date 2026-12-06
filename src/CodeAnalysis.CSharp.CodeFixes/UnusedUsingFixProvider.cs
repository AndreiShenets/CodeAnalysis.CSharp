using System.Collections.Immutable;
using System.Composition;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

// Stub until the tests are reviewed (#581).
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnusedUsingFixProvider))]
[Shared]
internal sealed class UnusedUsingFixProvider : CodeFixProvider
{
    private static readonly ImmutableArray<string> StaticFixableDiagnosticIds = [DiagnosticIds.Asca0002UnusedUsing];

    public override ImmutableArray<string> FixableDiagnosticIds => StaticFixableDiagnosticIds;

    public override Task RegisterCodeFixesAsync(CodeFixContext context) => Task.CompletedTask;

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;
}
