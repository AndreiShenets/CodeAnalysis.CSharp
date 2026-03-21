using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Analyzers;
using AndreiShenets.CodeAnalysis.CSharp.Analyzers.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(StructuralHonestyFixProvider))]
[Shared]
public sealed class StructuralHonestyFixProvider : CodeFixProvider
{
    private const string Title = "Fix structural honesty";

    private static readonly ImmutableArray<string> StaticFixableDiagnosticIds =
        [DiagnosticIds.Asca0001StructuralHonesty];

    public override ImmutableArray<string> FixableDiagnosticIds => StaticFixableDiagnosticIds;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        SyntaxNode? root =
            await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return;
        }

        SyntaxNode? node =
            root.FindToken(context.Span.Start)
                .Parent
                ?.AncestorsAndSelf()
                .FirstOrDefault(
                    f =>
                    {
                        switch (f.Kind())
                        {
                            case SyntaxKind.SimpleLambdaExpression:
                            case SyntaxKind.ParenthesizedLambdaExpression:
                            case SyntaxKind.InvocationExpression:
                            case SyntaxKind.AwaitExpression:
                            case SyntaxKind.AnonymousObjectCreationExpression:
                            case SyntaxKind.ArrayCreationExpression:
                            case SyntaxKind.ObjectCreationExpression:
                            case SyntaxKind.ImplicitArrayCreationExpression:
                            case SyntaxKind.StackAllocArrayCreationExpression:
                            case SyntaxKind.ImplicitObjectCreationExpression:
                            case SyntaxKind.ImplicitStackAllocArrayCreationExpression:
                            case SyntaxKind.WithInitializerExpression:
                            case SyntaxKind.WithExpression:
                            case SyntaxKind.AnonymousMethodExpression:
                            case SyntaxKind.QueryExpression:
                            case SyntaxKind.CollectionExpression:
                            case SyntaxKind.SwitchExpression:
                            case SyntaxKind.TupleExpression:
                            case SyntaxKind.ConditionalExpression:
                            case SyntaxKind.MultiLineRawStringLiteralToken:
                            case SyntaxKind.InterpolatedStringExpression:

                            case SyntaxKind.EqualsValueClause:
                            case SyntaxKind.SimpleAssignmentExpression:
                            case SyntaxKind.AddAssignmentExpression:
                            case SyntaxKind.SubtractAssignmentExpression:
                            case SyntaxKind.MultiplyAssignmentExpression:
                            case SyntaxKind.DivideAssignmentExpression:
                            case SyntaxKind.ModuloAssignmentExpression:
                            case SyntaxKind.AndAssignmentExpression:
                            case SyntaxKind.ExclusiveOrAssignmentExpression:
                            case SyntaxKind.OrAssignmentExpression:
                            case SyntaxKind.LeftShiftAssignmentExpression:
                            case SyntaxKind.RightShiftAssignmentExpression:
                            case SyntaxKind.CoalesceAssignmentExpression:
                            case SyntaxKind.UnsignedRightShiftAssignmentExpression:

                            case SyntaxKind.SimpleMemberAccessExpression:
                            case SyntaxKind.ConditionalAccessExpression:
                            case SyntaxKind.MemberBindingExpression:

                            case SyntaxKind.ArgumentList:

                            case SyntaxKind.ClassDeclaration:
                            case SyntaxKind.ParenthesizedExpression:
                                return true;
                            default:
                                return false;
                        }
                    }
                );

        if (node is null)
        {
            return;
        }

        Document document = context.Document;
        Diagnostic diagnostic = context.Diagnostics[0];

        CodeAction codeAction =
            CodeAction.Create(
                Title,
                ct => FixAsync(document, node, ct),
                $"AndreiShenets.CodeAnalysis.{DiagnosticIds.Asca0001StructuralHonesty}"
            );

        context.RegisterCodeFix(codeAction, diagnostic);
    }

    private static async Task<Document> FixAsync(
        Document document,
        SyntaxNode node,
        CancellationToken cancellationToken
    )
    {
        AnalyzerConfigOptions configOptions =
            document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider.GetOptions(node.SyntaxTree);

        SyntaxNode? fixedNode = StructuralHonesty.Fix(node, configOptions, cancellationToken);

        if (fixedNode is null || ReferenceEquals(node, fixedNode))
        {
            // No changes required.
            return document;
        }

        SyntaxNode root =
            await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Document does not support syntax tree.");

        SyntaxNode newRoot = root.ReplaceNode(node, fixedNode);

        return document.WithSyntaxRoot(newRoot);
    }

    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }
}
