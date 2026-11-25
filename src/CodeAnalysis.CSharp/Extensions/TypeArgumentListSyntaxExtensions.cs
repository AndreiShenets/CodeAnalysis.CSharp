using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeArgumentListSyntaxExtensions
{
    extension(TypeArgumentListSyntax node)
    {
        /// <summary>
        /// Formats list-owned layout at the opener's structural baseline, then chops a still-inline ordinary list
        /// whose current line is too long. Omitted-only lists collapse or keep protected arity instead and never
        /// expand for width. Opener placement belongs to the generic name; entry interiors keep their owners.
        /// </summary>
        /// <remarks>Width is measured on the opener's current line in its available parent context, ending at the
        /// opener of a following argument list that will be multiline, so value arguments chop first.</remarks>
        /// <example>At field level 1 and max_line_length = 26:
        /// <code><![CDATA[
        /// // Before:
        ///     System.Tuple<int, long>
        ///         value;
        ///     System.Type type =
        ///         typeof(System.Tuple<
        ///             ,
        ///         >);
        /// // After:
        ///     System.Tuple<
        ///         int,
        ///         long
        ///     >
        ///         value;
        ///     System.Type type =
        ///         typeof(System.Tuple<,>);
        /// ]]></code></example>
        internal (TypeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            if (node.IsOmittedOnly())
            {
                return node.ReformatOmitted(options, indentCount, newLine, cancellationToken);
            }

            bool authoredMultiline =
                node.IsAuthoredMultiline(
                    node.LessThanToken,
                    node.Arguments.GetWithSeparators(),
                    node.GreaterThanToken,
                    options,
                    indentationWalker,
                    cancellationToken
                );

            (TypeArgumentListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, authoredMultiline, newLine, cancellationToken);

            bool widthChanged = false;

            if (!authoredMultiline
                && node.WillChopForWidth(result, options, indentationWalker, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position.
        /// An ordinary list already spanning lines stays multiline, and a compact one chops when its line is too
        /// long. An omitted-only list stays multiline only when protective trivia blocks its collapse. Read-only.
        /// </summary>
        /// <example>At default width:
        /// <code><![CDATA[
        /// Tuple<
        ///     ,
        /// >              // false: the omitted list collapses
        /// Tuple<int>     // false
        /// Tuple<int
        /// >              // true
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (node.IsOmittedOnly())
            {
                return node.IsMultiline(cancellationToken) && !node.HasWhitespaceOnlyInterior();
            }

            return node.IsAuthoredMultiline(
                    node.LessThanToken,
                    node.Arguments.GetWithSeparators(),
                    node.GreaterThanToken,
                    options,
                    indentationWalker,
                    cancellationToken
                )
                || node.WillChopForWidth(node, options, indentationWalker, cancellationToken);
        }

        /// <summary>
        /// Decides width chopping of a compact ordinary list: the candidate's current line, measured in the list's
        /// parent context, exceeds the maximum length. Equality fits. When the name is the callee or type of a call,
        /// creation or primary base whose argument list will be multiline, the line ends at that list's opener,
        /// so value arguments chop first. Likewise, a declaration return type followed by an inline nonempty
        /// parameter list measures through that list's opener, since an overlong line chops the parameters first.
        /// A variable declaration type keeps the list compact when moving its first value below <c>=</c> fits.
        /// </summary>
        /// <example>At max_line_length = 36 and statement level 2:
        /// <code><![CDATA[
        /// J<string>("first", "second");         // false: measures "J<string>(" after the arguments chop
        /// System.Tuple.Create<int, string>(1, "a"); // true: "System.Tuple.Create<int, string>(" is still too long
        /// ]]></code>
        /// At max_line_length = 50 and declaration level 1:
        /// <code><![CDATA[
        /// public async Task<int> MAsync(string first, string second) // false: "public async Task<int> MAsync(" fits
        /// ]]></code></example>
        private bool WillChopForWidth(
            TypeArgumentListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (candidate.Arguments.Count == 0)
            {
                return false;
            }

            TypeArgumentListSyntax contextual = (TypeArgumentListSyntax)indentationWalker.GetInContext(node, candidate);
            SyntaxToken first = contextual.GetFirstToken();

            if (contextual.GetFollowingArgumentList() is { } arguments
                && first.Span.ConnectsOnTheSameLineWith(arguments.OpenParenToken.Span, contextual.SyntaxTree, cancellationToken)
                && arguments.WillBeMultiline(options, indentationWalker, cancellationToken)
            )
            {
                return contextual.AncestorsAndSelf()
                    .Last()
                    .IsMaxLineLengthExceeded(options, first, arguments.OpenParenToken, cancellationToken);
            }

            if (contextual.GetFollowingParameterList() is { Parameters.Count: > 0 } parameters
                && first.Span.ConnectsOnTheSameLineWith(parameters.OpenParenToken.Span, contextual.SyntaxTree, cancellationToken)
            )
            {
                return contextual.AncestorsAndSelf()
                    .Last()
                    .IsMaxLineLengthExceeded(options, first, parameters.OpenParenToken, cancellationToken);
            }

            if (contextual.GetFollowingInitializer() is { } initializer
                && initializer.FitsAfterValueSplit(contextual.AncestorsAndSelf().Last(), first, options, cancellationToken)
            )
            {
                return false;
            }

            return first.IsMaxLineLengthExceeded(options, cancellationToken);
        }

        /// <summary>
        /// Finds the initializer of the first declarator when the name owning this list is the type of a variable
        /// declaration, possibly reached through qualified, alias-qualified, nullable or array names. Reads
        /// ancestors only and never formats them.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// Dictionary<string, int> lookup = Create(); // lookup's "= Create()"
        /// Tuple<int>? value = null, other = null;    // value's "= null"
        /// Tuple<int> value;                          // null: no initializer
        /// ]]></code></example>
        private EqualsValueClauseSyntax? GetFollowingInitializer()
        {
            SyntaxNode? name = node.Parent;

            while (name?.Parent is { } parent
                && parent switch
                {
                    QualifiedNameSyntax qualified => qualified.Right == name,
                    AliasQualifiedNameSyntax aliased => aliased.Name == name,
                    NullableTypeSyntax nullable => nullable.ElementType == name,
                    ArrayTypeSyntax array => array.ElementType == name,
                    _ => false
                }
            )
            {
                name = parent;
            }

            return name?.Parent is VariableDeclarationSyntax declaration && declaration.Type == name
                ? declaration.Variables.FirstOrDefault()?.Initializer
                : null;
        }

        /// <summary>
        /// Finds the parameter list of the declaration whose return type is the name owning this list, possibly
        /// reached through qualified or alias-qualified names and nullable or array wrappers. Reads ancestors only
        /// and never formats them.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// Task<int> MAsync(string value)            // the method's (string value)
        /// Task<int>? NAsync(string value)           // the method's (string value)
        /// Task<int>[] OAsync(string value)          // the method's (string value)
        /// System.Threading.Tasks.Task<int> M()      // the method's ()
        /// System.Tuple<int> value;                  // null: not a return type
        /// ]]></code></example>
        private ParameterListSyntax? GetFollowingParameterList()
        {
            SyntaxNode? name = node.Parent;

            while (name?.Parent is { } parent
                && parent switch
                {
                    QualifiedNameSyntax qualified => qualified.Right == name,
                    AliasQualifiedNameSyntax aliased => aliased.Name == name,
                    NullableTypeSyntax nullable => nullable.ElementType == name,
                    ArrayTypeSyntax array => array.ElementType == name,
                    _ => false
                }
            )
            {
                name = parent;
            }

            return name?.Parent switch
            {
                MethodDeclarationSyntax method when method.ReturnType == name => method.ParameterList,
                LocalFunctionStatementSyntax function when function.ReturnType == name => function.ParameterList,
                DelegateDeclarationSyntax declaration when declaration.ReturnType == name => declaration.ParameterList,
                OperatorDeclarationSyntax declaration when declaration.ReturnType == name => declaration.ParameterList,
                _ => null
            };
        }

        /// <summary>
        /// Finds the argument list that directly follows the name owning this list: the name, possibly reached
        /// through qualified, alias-qualified, member-access or member-binding names, must be the callee of an
        /// invocation or the type of an object creation or primary base. This is an approved syntax-structure
        /// exception: it reads ancestors and that sibling list only, and never formats them.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// J<string>("first", "second")      // the invocation's ("first", "second")
        /// a.b.M<int>(1)                     // the invocation's (1)
        /// new System.Tuple<int, string>(1, "a") // the creation's (1, "a")
        /// System.Tuple<int> value;          // null: no argument list follows
        /// ]]></code></example>
        private ArgumentListSyntax? GetFollowingArgumentList()
        {
            SyntaxNode? name = node.Parent;

            while (name?.Parent is { } parent
                && parent switch
                {
                    QualifiedNameSyntax qualified => qualified.Right == name,
                    AliasQualifiedNameSyntax aliased => aliased.Name == name,
                    MemberAccessExpressionSyntax access => access.Name == name,
                    MemberBindingExpressionSyntax binding => binding.Name == name,
                    _ => false
                }
            )
            {
                name = parent;
            }

            return name?.Parent switch
            {
                InvocationExpressionSyntax invocation when invocation.Expression == name => invocation.ArgumentList,
                ObjectCreationExpressionSyntax creation when creation.Type == name => creation.ArgumentList,
                PrimaryConstructorBaseTypeSyntax entry when entry.Type == name => entry.ArgumentList,
                _ => null
            };
        }

        /// <summary>
        /// Normalizes entry, comma and closer boundaries at the supplied opener baseline, with optional chopping.
        /// Whitespace-only entry/comma breaks join first; the authored multiline shape is captured beforehand so
        /// joining never removes the list's only break. Entry interiors and opener placement are unchanged.
        /// </summary>
        /// <example>At opener level 1 with four spaces:
        /// <code><![CDATA[
        /// // Before:
        ///     System.Tuple<int
        ///     , long> value;
        /// // After:
        ///     System.Tuple<
        ///         int,
        ///         long
        ///     > value;
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expanded,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (TypeArgumentListSyntax result, bool joined) = node.JoinCommaBoundaries(cancellationToken);

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.LessThanToken,
                    result.Arguments.GetWithSeparators(),
                    result.GreaterThanToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Joins whitespace-only entry/comma boundaries without a separator. Protective trivia keeps a comma
        /// separate; entry interiors are untouched.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Before:
        /// Tuple<int
        ///     , long>
        /// // After this operation only:
        /// Tuple<int, long>
        /// // Before and after (unchanged: the comment protects the comma):
        /// Tuple<int // keep
        ///     , long>
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) JoinCommaBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Arguments.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Arguments[index].GetLastToken();
                SyntaxToken comma = node.Arguments.GetSeparator(index);

                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(comma, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[comma] = comma.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        /// <summary>
        /// Formats an omitted-only list, preserving arity. A multiline interior containing only whitespace and line
        /// breaks collapses, joining separated boundaries with no space and keeping already-inline spacing. Any
        /// protective trivia keeps the whole interior: each comma on its own line at baseline + 1 and the closer at
        /// baseline, with gaps removed and standalone comments at baseline + 1. Compact lists are unchanged.
        /// </summary>
        /// <example>At opener level 2:
        /// <code><![CDATA[
        /// // Before:
        ///         typeof(System.Tuple<
        ///             ,
        ///         >)
        ///         typeof(System.Tuple<, // slot
        /// ,>)
        /// // After:
        ///         typeof(System.Tuple<,>)
        ///         typeof(System.Tuple<
        ///             , // slot
        ///             ,
        ///         >)
        /// ]]></code></example>
        private (TypeArgumentListSyntax Node, bool Changed) ReformatOmitted(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (!node.IsMultiline(cancellationToken))
            {
                return (node, false);
            }

            List<SyntaxToken> tokens = [node.LessThanToken, .. node.Arguments.GetSeparators(), node.GreaterThanToken];
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            bool collapse = node.HasWhitespaceOnlyInterior();

            for (int index = 1; index < tokens.Count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxToken preceding = tokens[index - 1];
                SyntaxToken following = tokens[index];
                SyntaxTriviaList trailing;
                SyntaxTriviaList leading;
                bool trailingChanged;
                bool leadingChanged;

                if (collapse)
                {
                    (trailing, leading, bool joined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    trailingChanged = joined;
                    leadingChanged = joined;
                }
                else
                {
                    uint indentation =
                        following.IsKind(SyntaxKind.GreaterThanToken)
                            ? indentCount
                            : indentCount + 1;

                    (trailing, trailingChanged, leading, leadingChanged) =
                        preceding.ReformatBoundaryTrivia(
                            following,
                            BoundaryLayout.Attached(indentCount: indentation, breakRequired: true)
                                .WithCommentIndent(indentCount + 1),
                            options,
                            newLine,
                            cancellationToken
                        );
                }

                if (trailingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;
                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken current = replacements.TryGetValue(following, out SyntaxToken replacement) ? replacement : following;
                    replacements[following] = current.WithLeadingTrivia(leading);
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);
        }

        private bool IsOmittedOnly() =>
            node.Arguments.All(static argument => argument is OmittedTypeArgumentSyntax);

        /// <summary>Whether every trivia between the delimiters is whitespace or a line break.</summary>
        private bool HasWhitespaceOnlyInterior() =>
            node.LessThanToken.TrailingTrivia
                .Concat(
                    node.DescendantTokens()
                        .Where(token => token != node.LessThanToken && token != node.GreaterThanToken)
                        .SelectMany(token => token.LeadingTrivia.Concat(token.TrailingTrivia))
                )
                .Concat(node.GreaterThanToken.LeadingTrivia)
                .All(
                    static trivia =>
                        trivia.Kind()
                            is SyntaxKind.WhitespaceTrivia
                            or SyntaxKind.EndOfLineTrivia
                );

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.LessThanToken.Span.ConnectsOnTheSameLineWith(
                node.GreaterThanToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    extension(TypeArgumentListSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this type argument list's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// < T ,  U >
        /// // After:
        /// <T, U>
        /// ]]></code></example>
        internal (TypeArgumentListSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this type argument list's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsSeparatorOf(node.Arguments) && right.IsIn(node.Arguments) =>
                    InlineSeparator.Space,
                _ when left.Is(node.LessThanToken) => InlineSeparator.None,
                _ when left.IsIn(node.Arguments) => InlineSeparator.None,
                _ when right.Is(node.GreaterThanToken) => InlineSeparator.None,
                _ when right.IsSeparatorOf(node.Arguments) => InlineSeparator.None,
                _ => null
            };
    }
}
