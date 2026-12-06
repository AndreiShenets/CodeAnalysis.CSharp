using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Formatting;

/// <summary>
/// Node kinds explicitly decided to be not supported or to have nothing to format in their scope. Every other node
/// kind Roslyn defines must have a registered formatter.
/// </summary>
internal static class UnsupportedKinds
{
    internal static ImmutableArray<SyntaxKind> All { get; } =
        [
            // Documentation comments are protected content; Roslyn's default formatter keeps them verbatim too.
            SyntaxKind.SingleLineDocumentationCommentTrivia,
            SyntaxKind.MultiLineDocumentationCommentTrivia,
            SyntaxKind.XmlElement,
            SyntaxKind.XmlElementStartTag,
            SyntaxKind.XmlElementEndTag,
            SyntaxKind.XmlEmptyElement,
            SyntaxKind.XmlTextAttribute,
            SyntaxKind.XmlCrefAttribute,
            SyntaxKind.XmlNameAttribute,
            SyntaxKind.XmlName,
            SyntaxKind.XmlPrefix,
            SyntaxKind.XmlText,
            SyntaxKind.XmlCDataSection,
            SyntaxKind.XmlComment,
            SyntaxKind.XmlProcessingInstruction,
            SyntaxKind.TypeCref,
            SyntaxKind.QualifiedCref,
            SyntaxKind.NameMemberCref,
            SyntaxKind.IndexerMemberCref,
            SyntaxKind.OperatorMemberCref,
            SyntaxKind.ConversionOperatorMemberCref,
            SyntaxKind.ExtensionMemberCref,
            SyntaxKind.CrefParameterList,
            SyntaxKind.CrefBracketedParameterList,
            SyntaxKind.CrefParameter,
            // One token: no gaps between own parts; the surrounding gaps belong to the parent.
            SyntaxKind.IdentifierName,
            SyntaxKind.PredefinedType,
            SyntaxKind.ThisExpression,
            SyntaxKind.BaseExpression,
            SyntaxKind.FieldExpression,
            SyntaxKind.OmittedArraySizeExpression,
            SyntaxKind.OmittedTypeArgument,
            SyntaxKind.DiscardDesignation,
            SyntaxKind.DiscardPattern,
            SyntaxKind.SingleVariableDesignation,
            SyntaxKind.DefaultConstraint,
            // Nothing to format: a single child, literal text, a directive part or malformed code.
            SyntaxKind.ConstantPattern,
            SyntaxKind.TypePattern,
            SyntaxKind.TypeConstraint,
            SyntaxKind.InterpolatedStringText,
            SyntaxKind.LineDirectivePosition,
            SyntaxKind.IncompleteMember,
            // No gaps of their own: one token, or a single child that a parent places.
            SyntaxKind.FunctionPointerUnmanagedCallingConvention,
            SyntaxKind.EmptyStatement,
            SyntaxKind.ElementBindingExpression,
            SyntaxKind.ImplicitElementAccess,
            SyntaxKind.ExpressionElement,
            SyntaxKind.SimpleBaseType,
            SyntaxKind.GlobalStatement,
            // A format clause's text, including spaces after its colon, is literal content.
            SyntaxKind.InterpolationFormatClause,
            // Directives and skipped tokens are protected content.
            SyntaxKind.BadDirectiveTrivia,
            SyntaxKind.DefineDirectiveTrivia,
            SyntaxKind.UndefDirectiveTrivia,
            SyntaxKind.IfDirectiveTrivia,
            SyntaxKind.ElifDirectiveTrivia,
            SyntaxKind.ElseDirectiveTrivia,
            SyntaxKind.EndIfDirectiveTrivia,
            SyntaxKind.RegionDirectiveTrivia,
            SyntaxKind.EndRegionDirectiveTrivia,
            SyntaxKind.ErrorDirectiveTrivia,
            SyntaxKind.WarningDirectiveTrivia,
            SyntaxKind.LineDirectiveTrivia,
            SyntaxKind.LineSpanDirectiveTrivia,
            SyntaxKind.PragmaWarningDirectiveTrivia,
            SyntaxKind.PragmaChecksumDirectiveTrivia,
            SyntaxKind.ReferenceDirectiveTrivia,
            SyntaxKind.LoadDirectiveTrivia,
            SyntaxKind.ShebangDirectiveTrivia,
            SyntaxKind.IgnoredDirectiveTrivia,
            SyntaxKind.NullableDirectiveTrivia,
            SyntaxKind.PreprocessingMessageTrivia,
            SyntaxKind.SkippedTokensTrivia,
        ];
}
