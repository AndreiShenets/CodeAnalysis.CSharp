using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class VariableDeclarationSyntaxExtensions
{
    extension(VariableDeclarationSyntax node)
    {
        /// <summary>
        /// Predicts whether this declaration's own reductions leave the host's current line fitting, so a host
        /// can leave its header placement unchanged. With several declarators the list is always chopped, so the
        /// line ends at an inline first comma unless the first initializer's split already suffices; a separated
        /// comma predicts no fit. A single declarator relies on its initializer split. No layout is generated,
        /// applied or requested.
        /// </summary>
        /// <example>With a field host at baseline 1:
        /// <code>
        /// // Input: public static int LongMemberName = 1; (max_line_length = 38)
        /// // Result: true; "    public static int LongMemberName =" fits.
        /// // Input: public static int LongMemberName; (max_line_length = 38)
        /// // Result: false; there is no initializer reduction.
        /// // Input: public static int First = 1, Second = 2; (max_line_length = 32)
        /// // Result: true; "    public static int First = 1," fits.
        /// </code></example>
        internal bool FitsAfterDeclaratorSplits(
            SyntaxNode context,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (node.Variables.Count == 1)
            {
                return node.Variables[0].Initializer is { } initializer
                    && initializer.FitsAfterValueSplit(
                        context,
                        node.GetFirstToken(),
                        options,
                        indentCount,
                        cancellationToken
                    );
            }

            SyntaxToken firstComma = node.Variables.GetSeparator(0);

            // Only an inline comma ends the first declarator's line; a separated comma predicts no fit.
            bool commaInline =
                firstComma.GetPreviousToken()
                    .Span
                    .ConnectsOnTheSameLineWith(firstComma.Span, node.SyntaxTree, cancellationToken);

            return (
                    commaInline
                    && !context.IsMaxLineLengthExceeded(options, firstComma, indentCount, firstComma, cancellationToken)
                )
                || (
                    node.Variables[0].Initializer is { } firstInitializer
                    && firstInitializer.FitsAfterValueSplit(
                        context,
                        node.GetFirstToken(),
                        options,
                        indentCount,
                        cancellationToken
                    )
                );
        }

        /// <summary>
        /// Formats the type/first-declarator and declarator/comma boundaries after the host places the declaration.
        /// Several declarators are always chopped one per line after the first; commas join their preceding
        /// declarator unless trivia protects the separation. A leading declaration whose line still exceeds the
        /// maximum width moves its declarators below the type when the type is wider than one indentation level
        /// and the first initializer's own split does not suffice. Separated declarators use one flat level beyond
        /// the host baseline. The host owns modifiers, terminators and the declaration start; type, declarator and
        /// initializer interiors keep their own owners.
        /// </summary>
        /// <example>At field baseline 1 with max_line_length = 30:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int First = 1, Second = 2;
        ///     System.Int32 VeryLongNameX;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int First = 1,
        ///         Second = 2;
        ///     System.Int32
        ///         VeryLongNameX;
        /// }
        /// // Before and after (unchanged: "long" is not wider than four-space indentation):
        /// class C
        /// {
        ///     long VeryLongFieldNameAbcd;
        /// }
        /// </code></example>
        internal (VariableDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint continuationIndentCount = indentationWalker.GetIndentCount(node) + 1;

            (VariableDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, continuationIndentCount, newLine, cancellationToken);

            // A type that spans lines only through breaks its owners will join counts as one line: moving the
            // declarators is the rightmost width reduction, so it is measured on the joined line. Asked without a
            // maximum width, the type's prediction leaves out its own width reductions, which apply later.
            bool typeJoins =
                node.Type.HasMultilineSpan(cancellationToken)
                && !node.Type.WillBeMultiline(
                    new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding),
                    indentationWalker,
                    cancellationToken
                );

            if (!indentationWalker.IsLeading(node)
                || !result.CanMoveDeclaratorsForWidth(options, continuationIndentCount - 1, typeJoins, cancellationToken)
                || !(
                    typeJoins
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            node,
                            result,
                            result.Type.GetFirstToken(),
                            result.Variables[0].GetFirstToken(),
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(node, result, options)
                )
            )
            {
                return (result, changed);
            }

            (result, _) =
                result.ReformatBoundaries(
                    [result.Type, result.Variables[0]],
                    BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, true);
        }

        /// <summary>
        /// Normalizes the separated-name boundary and declarator list at the continuation level, chopping two or
        /// more declarators after the first and joining whitespace-separated commas to their preceding declarator.
        /// Preserves an inline first declarator, inline spacing, protective trivia and every child interior.
        /// </summary>
        /// <example>With <c>continuationIndentCount = 2</c> and four-space indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     int First
        ///
        ///             , Second
        ///   , Third;
        /// }
        /// // After:
        /// class C
        /// {
        ///     int First,
        ///         Second,
        ///         Third;
        /// }
        /// // Before and after (unchanged: the comment protects the comma's separation):
        /// class C
        /// {
        ///     int First // first
        ///         ,
        ///         Second;
        /// }
        /// </code></example>
        private (VariableDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint continuationIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool chopped = node.Variables.Count > 1;
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];
            NormalizeBoundary(node.Type.GetLastToken(), node.Variables[0], required: false);
            SyntaxToken previous = node.Variables[0].GetLastToken();

            foreach (SyntaxNodeOrToken part in node.Variables.GetWithSeparators())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (part == node.Variables[0])
                {
                    continue;
                }

                NormalizeBoundary(previous, part, required: chopped && part.IsNode, joinComma: part.IsToken);
                previous = part.IsNode ? part.AsNode()!.GetLastToken() : part.AsToken();
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            // Only boundary edges move; a declarator's descendant lines never shift with its start.
            void NormalizeBoundary(
                SyntaxToken preceding,
                SyntaxNodeOrToken following,
                bool required,
                bool joinComma = false
            )
            {
                (SyntaxTriviaList trailing, bool trailingChanged, SyntaxTriviaList leading, bool leadingChanged) =
                    preceding.ReformatBoundaryTrivia(
                        following,
                        BoundaryLayout.Structural(continuationIndentCount, required),
                        options,
                        newLine,
                        cancellationToken
                    );

                if (joinComma)
                {
                    (SyntaxTriviaList joinedTrailing, SyntaxTriviaList joinedLeading, bool joined) =
                        preceding.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                    if (joined)
                    {
                        trailing = joinedTrailing;
                        leading = joinedLeading;
                        trailingChanged = true;
                        leadingChanged = true;
                    }
                }

                if (trailingChanged)
                {
                    SyntaxToken current =
                        replacements.TryGetValue(preceding, out SyntaxToken replacement) ? replacement : preceding;

                    replacements[preceding] = current.WithTrailingTrivia(trailing);
                }

                if (leadingChanged)
                {
                    SyntaxToken token = following.IsNode ? following.AsNode()!.GetFirstToken() : following.AsToken();

                    SyntaxToken current =
                        replacements.TryGetValue(token, out SyntaxToken replacement) ? replacement : token;

                    replacements[token] = current.WithLeadingTrivia(leading);
                }
            }
        }

        /// <summary>
        /// Tests whether moving the declarators below the type is an eligible width reduction: the first declarator
        /// still shares the type's line, the single-line type is wider than one indentation level, and the first
        /// initializer's own split after a trailing equals would not already make the line fit.
        /// Measures the current line text, which the host has already placed; a type that will join is measured as
        /// one line from the declaration baseline <paramref name="indentCount"/> through the equals.
        /// </summary>
        /// <example>With four-space indentation and max_line_length = 30:
        /// <code>
        /// // Input: System.Int32 SixteenCharsName = 1;
        /// // Result: true; "    System.Int32 SixteenCharsName =" still exceeds 30.
        /// // Input: System.Int32 MemberName = 1;
        /// // Result: false; "    System.Int32 MemberName =" fits, so the initializer splits instead.
        /// // Input: long VeryLongFieldNameAbcd;
        /// // Result: false; "long" is not wider than four columns.
        /// </code></example>
        private bool CanMoveDeclaratorsForWidth(
            FormattingOptions options,
            uint indentCount,
            bool typeJoins,
            CancellationToken cancellationToken
        )
        {
            TypeSyntax type = node.Type;
            VariableDeclaratorSyntax first = node.Variables[0];

            if (!type.GetLastToken()
                    .Span
                    .ConnectsOnTheSameLineWith(first.GetFirstToken().Span, node.SyntaxTree, cancellationToken)
                || (!typeJoins && type.Span.IsMultiline(node.SyntaxTree, cancellationToken))
                || !(
                    typeJoins
                        ? type.GetFirstToken().IsJoinedSyntaxWidthExceeded(
                            type.GetLastToken(),
                            options.IndentSize,
                            options.IndentSize,
                            cancellationToken
                        )
                        : type.GetFirstToken().IsSyntaxWidthExceeded(
                            type.GetLastToken(),
                            options.IndentSize,
                            options.IndentSize,
                            cancellationToken
                        )
                )
            )
            {
                return false;
            }

            if (first.Initializer is not { } initializer)
            {
                return true;
            }

            // A type that will join is measured as one line from the declaration's baseline through the trailing
            // equals.
            if (typeJoins)
            {
                long indentWidth = (long)indentCount * options.IndentSize;

                return !initializer.EqualsToken.Span.ConnectsOnTheSameLineWith(
                        initializer.Value.GetFirstToken().Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                    || indentWidth >= options.MaxLineLength
                    || node.GetFirstToken().IsJoinedSyntaxWidthExceeded(
                        initializer.EqualsToken,
                        (uint)(options.MaxLineLength - indentWidth),
                        options.IndentSize,
                        cancellationToken
                    );
            }

            return !initializer.FitsAfterValueSplit(node, node.GetFirstToken(), options, cancellationToken);
        }
    }

    extension(VariableDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this variable declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// int  i = 0 ,  j = 10
        /// // After:
        /// int i = 0, j = 10
        /// ]]></code></example>
        internal (VariableDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this variable declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.IsIn(node.Variables) => InlineSeparator.None,
                _ when left.IsSeparatorOf(node.Variables) => InlineSeparator.Space,
                _ => null
            };
    }
}
