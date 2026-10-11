using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class DeclarationSyntaxExtensions
{
    extension(SyntaxNode declaration)
    {
        /// <summary>
        /// Returns the declaration-name component supplying constraint-section continuation indentation.
        /// Uses the combined explicit-interface name's start and the extension declaration's own start.
        /// </summary>
        /// <example>
        /// For <c>class C&lt;T&gt; where T : class { }</c>, returns C's identifier.
        /// For <c>void I.M&lt;T&gt;() where T : class { }</c>, returns the explicit-interface specifier.
        /// </example>
        internal SyntaxNodeOrToken GetDeclarationNameComponent() =>
            declaration switch
            {
                MethodDeclarationSyntax method =>
                    method.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? method.Identifier,
                LocalFunctionStatementSyntax function => function.Identifier,
                TypeDeclarationSyntax type when type.Identifier.RawKind != 0 => type.Identifier,
                DelegateDeclarationSyntax @delegate => @delegate.Identifier,
                _ => declaration
            };

        /// <summary>
        /// Returns the first non-attribute header token without observing attribute interiors.
        /// </summary>
        /// <example>
        /// For <c>[System.Obsolete] public class C { }</c>, returns public.
        /// For <c>class C { }</c>, returns class.
        /// </example>
        internal SyntaxToken GetFirstHeaderToken()
        {
            SyntaxList<AttributeListSyntax> attributes =
                declaration switch
                {
                    MemberDeclarationSyntax member => member.AttributeLists,
                    LocalFunctionStatementSyntax function => function.AttributeLists,
                    AccessorDeclarationSyntax accessor => accessor.AttributeLists,
                    _ => default
                };

            return attributes.Count == 0
                ? declaration.GetFirstToken()
                : attributes[attributes.Count - 1].GetLastToken().GetNextToken();
        }
    }

    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Places direct constraint clauses as one aligned section, preserving clause interiors and other host boundaries.
        /// Eligible child joins must already be applied. The caller supplies the declaration-name continuation level.
        /// </summary>
        /// <example>
        /// At section level 1 with default options, this operation changes only clause-start boundaries:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T, U>
        ///     where T
        ///         : class, new() where U : class
        /// { }
        /// // After:
        /// class C<T, U>
        ///     where T
        ///         : class, new()
        ///     where U : class
        /// { }
        /// ]]></code>
        /// A fitting inline section after a single-line header is unchanged (Changed = false).
        /// </example>
        internal (TNode Node, bool Changed) ReformatConstraintSection(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool expandForWidth = false
        )
        {
            TypeParameterConstraintClauseSyntax[] clauses =
                node.ChildNodes().OfType<TypeParameterConstraintClauseSyntax>().ToArray();

            if (clauses.Length == 0)
            {
                return (node, false);
            }

            SyntaxToken previous = clauses[0].WhereKeyword.GetPreviousToken();

            bool expanded =
                expandForWidth
                || clauses.Length > 2
                || TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, previous.Span.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken)
                || clauses.Any(
                    clause =>
                        clause.Span.IsMultiline(node.SyntaxTree, cancellationToken)
                        || !clause.WhereKeyword.GetPreviousToken()
                            .Span.ConnectsOnTheSameLineWith(
                                clause.WhereKeyword.Span,
                                node.SyntaxTree,
                                cancellationToken
                            )
                );

            return node.ReformatBoundaries(
                [previous, .. clauses],
                BoundaryLayout.Structural(indentCount, expanded),
                options,
                newLine,
                cancellationToken
            );
        }
    }
}
