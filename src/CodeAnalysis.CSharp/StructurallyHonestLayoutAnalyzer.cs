using System;
using System.Collections.Immutable;
using CodeAnalysis.CSharp.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CodeAnalysis.CSharp;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class StructurallyHonestLayoutAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<DiagnosticDescriptor> StaticSupportedDiagnostics =
        [DiagnosticRules.StructurallyHonestLayout];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => StaticSupportedDiagnostics;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(
            static f => AnalyzeNode(f),
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.ParenthesizedLambdaExpression,
            SyntaxKind.InvocationExpression,
            SyntaxKind.AwaitExpression,
            SyntaxKind.AnonymousObjectCreationExpression,
            SyntaxKind.ArrayCreationExpression,
            SyntaxKind.ObjectCreationExpression,
            SyntaxKind.ImplicitArrayCreationExpression,
            SyntaxKind.StackAllocArrayCreationExpression,
            SyntaxKind.ImplicitObjectCreationExpression,
            SyntaxKind.ImplicitStackAllocArrayCreationExpression,
            SyntaxKind.WithInitializerExpression,
            SyntaxKind.AnonymousMethodExpression,
            SyntaxKind.QueryExpression,
            SyntaxKind.SwitchExpression,
            SyntaxKind.TupleExpression,
            SyntaxKind.ConditionalExpression,
            SyntaxKind.MultiLineRawStringLiteralToken,
            SyntaxKind.InterpolatedStringExpression,

            SyntaxKind.EqualsValueClause,
            SyntaxKind.SimpleAssignmentExpression,
            SyntaxKind.AddAssignmentExpression,
            SyntaxKind.SubtractAssignmentExpression,
            SyntaxKind.MultiplyAssignmentExpression,
            SyntaxKind.DivideAssignmentExpression,
            SyntaxKind.ModuloAssignmentExpression,
            SyntaxKind.AndAssignmentExpression,
            SyntaxKind.ExclusiveOrAssignmentExpression,
            SyntaxKind.OrAssignmentExpression,
            SyntaxKind.LeftShiftAssignmentExpression,
            SyntaxKind.RightShiftAssignmentExpression,
            SyntaxKind.CoalesceAssignmentExpression,
            SyntaxKind.UnsignedRightShiftAssignmentExpression,

            SyntaxKind.ClassDeclaration,
            SyntaxKind.ParenthesizedExpression,

            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxKind.ConditionalAccessExpression,
            SyntaxKind.MemberBindingExpression,

            SyntaxKind.ArgumentList
        );
    }

    private static void AnalyzeNode(SyntaxNodeAnalysisContext context)
    {
        throw new NotImplementedException();

        // CancellationToken cancellationToken = context.CancellationToken;
        // SyntaxNode node = context.Node;
        //
        // AnalyzerConfigOptions configOptions = context.GetConfigOptions();
        // bool changesRequired = StructuralHonesty.Analyze(node, configOptions, cancellationToken);
        //
        // if (!changesRequired)
        // {
        //     return;
        // }
        //
        // TextSpan span = node.GetSpan();
        //
        // bool absorbingDiagnosticExists =
        //     node.SyntaxTree.GetDiagnostics()
        //         .Any(
        //             d =>
        //                 d.Id == DiagnosticRules.FixStructuralHonesty.Id
        //                 && d.Location.SourceSpan.Contains(span)
        //         );
        //
        // if (absorbingDiagnosticExists)
        // {
        //     return;
        // }
        //
        // DiagnosticHelpers.ReportDiagnostic(
        //     context,
        //     DiagnosticRules.FixStructuralHonesty,
        //     Location.Create(node.SyntaxTree, span)
        // );
    }
}
