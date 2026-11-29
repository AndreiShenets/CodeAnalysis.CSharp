using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EnumDeclarationSyntaxExtensions
{
    extension(EnumDeclarationSyntax node)
    {
        /// <summary>
        /// Formats enum-owned header, attribute exterior, body, comma and terminator boundaries.
        /// Applies required layout before attribute exterior width, body expansion, underlying-type placement,
        /// identifier continuation, then keyword and modifier continuations. Member values and attribute/base-list interiors remain delegated.
        /// </summary>
        /// <example>With default options and baseline zero:
        /// <code>
        /// // Before:
        /// enum E
        /// { A, B }
        /// // After:
        /// enum E
        /// {
        ///     A,
        ///     B
        /// }
        /// // Before and after (unchanged):
        /// enum E { A, B, C }
        /// </code></example>
        internal (EnumDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            bool preserveMultiline = node.WillBeMultilineFromHeader(options, indentationWalker, cancellationToken);
            bool? baseListStaysMultiline = node.BaseList?.StaysMultiline(options, indentationWalker, cancellationToken);

            (EnumDeclarationSyntax result, bool changed) = node.JoinMemberCommas(cancellationToken);

            (result, bool structureChanged) =
                result.ReformatStructure(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    preserveMultiline,
                    baseListStaysMultiline
                );

            bool expandForWidth =
                result.ExceedsCompactThreshold(options, cancellationToken)
                || result.IsMaxLineLengthExceeded(options, result.OpenBraceToken, cancellationToken);

            (result, bool bodyChanged) =
                result.ReformatBody(options, indentCount, newLine, cancellationToken, expandForWidth);

            (result, bool baseChanged) =
                result.ReformatBasePlacement(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    forWidth: true,
                    baseListStaysMultiline
                );

            (result, bool identifierChanged) =
                result.ReformatIdentifierForWidth(options, indentCount, newLine, cancellationToken);

            (result, bool prefixChanged) =
                result.ReformatPrefixForWidth(options, indentCount, newLine, cancellationToken);

            bool reconciled = false;

            if (bodyChanged || baseChanged || identifierChanged || prefixChanged)
            {
                (result, reconciled) =
                    result.ReformatStructure(
                        options,
                        indentCount,
                        newLine,
                        cancellationToken,
                        baseListStaysMultiline: baseListStaysMultiline
                    );
            }

            return (
                result,
                changed
                    || structureChanged
                    || bodyChanged
                    || baseChanged
                    || identifierChanged
                    || prefixChanged
                    || reconciled
            );
        }

        /// <summary>
        /// Moves prefix parts that no longer share the identifier's line: the keyword and then modifiers
        /// after the first, right to left, while each part's line still exceeds width. The first part never moves.
        /// </summary>
        /// <example>At baseline 0 and max_line_length = 10:
        /// <code>
        /// // Before:
        /// public enum
        ///     LongEnumName
        /// { }
        /// // After:
        /// public
        ///     enum
        ///     LongEnumName
        /// { }
        /// // Before and after (parts on the identifier's line stay, unchanged):
        /// public enum E { }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) ReformatPrefixForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatHeaderPrefixForWidth(
                static declaration => [.. declaration.Modifiers, declaration.EnumKeyword],
                static declaration => declaration.Identifier,
                indentCount + 1,
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Establishes flat header continuations, whole underlying-type placement, required body layout,
        /// and attribute exterior placement. The containing owner establishes this declaration's first start.
        /// </summary>
        /// <example>At baseline zero:
        /// <code>
        /// // Before:
        /// public
        /// enum
        /// E { A }
        /// // After:
        /// public
        ///     enum
        ///     E
        /// {
        ///     A
        /// }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool preserveMultiline = false,
            bool? baseListStaysMultiline = null
        )
        {
            (EnumDeclarationSyntax result, bool headerChanged) =
                node.ReformatBoundaries(
                    [.. node.Modifiers, node.EnumKeyword, node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool baseChanged) =
                result.ReformatBasePlacement(
                    options,
                    indentCount,
                    newLine,
                    cancellationToken,
                    baseListStaysMultiline: baseListStaysMultiline
                );

            (result, bool bodyChanged) =
                result.ReformatBody(options, indentCount, newLine, cancellationToken, preserveMultiline);

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            return (result, headerChanged || baseChanged || bodyChanged || attributesChanged);
        }

        /// <summary>
        /// Joins only whitespace-separated member/comma boundaries before measuring layout.
        /// The caller retains authored multiline declaration shape even when joining removes its last break.
        /// The comma belongs to the enum; the preceding member's interior and protected trivia remain unchanged.
        /// </summary>
        /// <example>
        /// <code>
        /// // Before:
        /// enum E
        /// {
        ///     A =
        ///         1
        ///     ,
        ///     B
        /// }
        /// // After:
        /// enum E
        /// {
        ///     A =
        ///         1,
        ///     B
        /// }
        /// // Before and after (unchanged: the comment guards the comma):
        /// enum E
        /// {
        ///     A // retained
        ///     ,
        ///     B
        /// }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) JoinMemberCommas(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            for (int index = 0; index < node.Members.SeparatorCount; index++)
            {
                SyntaxToken previous = node.Members[index].GetLastToken();
                SyntaxToken comma = node.Members.GetSeparator(index);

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
        /// Applies the direct-member-count or local-length trigger to an otherwise single-line nonempty enum:
        /// more than three members, or local text longer than 50 characters.
        /// Measurement includes same-line leading attributes and the optional semicolon, but excludes indentation
        /// and exterior trailing trivia. Uses shared measurement of the selected token range.
        /// </summary>
        /// <example>
        /// <code>
        /// enum ExactlyFiftyCharactersLongNameABC { A, B, C }
        /// // False: three members, exactly 50 units.
        /// enum ExactlyFiftyCharactersLongNameABCD { A, B, C }
        /// // True: 51 units.
        /// enum E { A, B, C, D }
        /// // True: four members, despite the short text.
        /// </code></example>
        private bool ExceedsCompactThreshold(FormattingOptions options, CancellationToken cancellationToken)
        {
            SyntaxToken first = node.GetFirstHeaderToken();
            SyntaxToken last = node.SemicolonToken.RawKind != 0 ? node.SemicolonToken : node.CloseBraceToken;

            // A break inside a part that its owner keeps expands the body before this trigger runs.
            if (node.Members.Count == 0 || node.HasBreakBetweenDirectParts(first, last, cancellationToken))
            {
                return false;
            }

            if (node.Members.Count > 3)
            {
                return true;
            }

            foreach (AttributeListSyntax list in node.AttributeLists)
            {
                if (list.OpenBracketToken.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken))
                {
                    first = list.OpenBracketToken;
                    break;
                }
            }

            return first.IsJoinedSyntaxWidthExceeded(last, 50, options.IndentSize, cancellationToken);
        }

        /// <summary>
        /// Places the whole underlying-type list one level beyond the name when required by multiline shape
        /// or width. Preserves an authored trailing colon; colon/type joining and type interiors stay list-owned.
        /// </summary>
        /// <example>At baseline zero:
        /// <code>
        /// // Before:
        /// enum
        ///     E : byte
        /// { }
        /// // After:
        /// enum
        ///     E
        ///         : byte
        /// { }
        /// // Before and after (unchanged):
        /// enum E :
        ///     byte
        /// { }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) ReformatBasePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forWidth = false,
            bool? baseListStaysMultiline = null
        )
        {
            if (node.BaseList is not { } baseList)
            {
                return (node, false);
            }

            bool trailingColon =
                node.Identifier.Span.ConnectsOnTheSameLineWith(baseList.ColonToken.Span, node.SyntaxTree, cancellationToken)
                && TextSpan.FromBounds(baseList.ColonToken.SpanStart, baseList.ColonToken.FullSpan.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken);

            bool required =
                !trailingColon
                && (
                    TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Identifier.Span.End)
                        .IsMultiline(node.SyntaxTree, cancellationToken)
                    || baseList.RequiresChopping(options, cancellationToken, baseListStaysMultiline)
                    || (forWidth && node.IsMaxLineLengthExceeded(options, baseList.ColonToken, cancellationToken))
                );

            uint continuation =
                indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                        node.Identifier.Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                        ? 1u
                        : 2u
                );

            return node.ReformatBoundaries(
                [node.Identifier, baseList],
                BoundaryLayout.Structural(continuation, required),
                options,
                newLine,
                cancellationToken
            );
        }

        /// <summary>
        /// Places braces, direct member starts, separators and the optional terminator without shifting member interiors.
        /// A multiline non-attribute declaration chops nonempty bodies; width can request the same expansion.
        /// Compact empty braces move intact, while authored multiline empty bodies retain their shape.
        /// </summary>
        /// <example>At baseline zero:
        /// <code>
        /// // Before:
        /// enum E
        /// { A, B, }
        /// // After:
        /// enum E
        /// {
        ///     A,
        ///     B,
        /// }
        /// // Before:
        /// enum
        ///     E { }
        /// // After:
        /// enum
        ///     E
        /// { }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) ReformatBody(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            bool forceExpansion = false
        )
        {
            bool bodyMultiline =
                TextSpan.FromBounds(node.OpenBraceToken.SpanStart, node.CloseBraceToken.Span.End)
                    .IsMultiline(node.SyntaxTree, cancellationToken);

            // A break inside a part belongs to the part's owner; the caller predicts the parts that stay multiline.
            bool expanded =
                forceExpansion
                || node.HasBreakBetweenDirectParts(node.GetFirstHeaderToken(), node.GetLastToken(), cancellationToken);

            (EnumDeclarationSyntax result, bool placementChanged) =
                node.ReformatBoundaries(
                    [node.GetLastHeaderPart(), node.OpenBraceToken],
                    BoundaryLayout.Structural(indentCount, expanded),
                    options,
                    newLine,
                    cancellationToken
                );

            bool bodyChanged;

            if (result.Members.Count == 0)
            {
                (result, bodyChanged) =
                    result.ReformatBoundaries(
                        [result.OpenBraceToken, result.CloseBraceToken],
                        BoundaryLayout.EmptyBlock(indentCount, indentCount + 1, bodyMultiline),
                        options,
                        newLine,
                        cancellationToken
                    );
            }
            else
            {
                (result, bodyChanged) =
                    result.ReformatSeparatedListBoundaries(
                        result.OpenBraceToken,
                        result.Members.GetWithSeparators(),
                        result.CloseBraceToken,
                        options,
                        indentCount,
                        expanded,
                        newLine,
                        cancellationToken
                    );
            }

            bool terminatorChanged = false;

            if (result.SemicolonToken.RawKind != 0)
            {
                (result, terminatorChanged) =
                    result.ReformatBoundaries(
                        [result.CloseBraceToken, result.SemicolonToken],
                        BoundaryLayout.Structural(indentCount, breakRequired: false),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            return (result, placementChanged || bodyChanged || terminatorChanged);
        }

        /// <summary>
        /// Moves an inline identifier to the flat continuation when its current line remains overlong.
        /// It stays after code not wider than one indentation level, since moving gains no width.
        /// Already-separated identifiers remain unchanged; the enum keyword and modifiers move in a later step.
        /// </summary>
        /// <example>At baseline zero and maximum width 15:
        /// <code>
        /// // Before:
        /// public enum LongName
        /// { }
        /// // After:
        /// public enum
        ///     LongName
        /// { }
        /// </code></example>
        private (EnumDeclarationSyntax Node, bool Changed) ReformatIdentifierForWidth(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.EnumKeyword.Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
            && node.IsMaxLineLengthExceeded(options, node.Identifier, cancellationToken)
            && !node.Identifier.FollowsNarrowLeftPart(options, cancellationToken)
                ? node.ReformatBoundaries(
                    [node.EnumKeyword, node.Identifier],
                    BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                )
                : (node, false);

        /// <summary>
        /// Predicts whether the declaration from its first header token will be multiline after its parts' own
        /// formatting: a break remains between two adjacent parts, or a part after the attributes will be multiline.
        /// Attribute placement does not count. Call on the original declaration; read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// enum E : System
        ///     .Byte { A }       // false: the base type's break joins
        /// enum E { A = -
        ///     1, B }            // false: the member value's break joins
        /// enum E
        /// { A }                 // true: the break before { remains
        /// </code></example>
        private bool WillBeMultilineFromHeader(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasBreakBetweenDirectParts(node.GetFirstHeaderToken(), node.GetLastToken(), cancellationToken)
            || node.ChildNodes()
                .Where(part => part is not AttributeListSyntax)
                .Any(part => part.WillBeMultiline(options, indentationWalker, cancellationToken));

        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0 ? node.Modifiers[0] : node.EnumKeyword;

        private SyntaxNodeOrToken GetLastHeaderPart() =>
            node.BaseList?.AsSyntaxNodeOrToken() ?? node.Identifier;
    }

    extension(EnumDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this enum declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// public  enum  E  : byte  {  A ,  B ,  } ;
        /// // After:
        /// public enum E : byte { A, B, };
        /// ]]></code></example>
        internal (EnumDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this enum declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.EnumKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.IsSeparatorOf(node.Members) => InlineSeparator.Space,
                _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
                _ when left.Is(node.BaseList) => InlineSeparator.Space,
                _ when right.Is(node.CloseBraceToken) => InlineSeparator.Space,
                _ when right.IsSeparatorOf(node.Members) => InlineSeparator.None,
                _ when right.Is(node.EnumKeyword) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ => null
            };
    }
}
