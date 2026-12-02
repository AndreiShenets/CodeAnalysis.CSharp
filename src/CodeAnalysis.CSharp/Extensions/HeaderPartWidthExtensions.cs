using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class HeaderPartWidthExtensions
{
    extension<TNode>(TNode node) where TNode : SyntaxNode
    {
        /// <summary>
        /// Moves inline header prefix parts after the first to the continuation baseline, right to left,
        /// one part per step while that part's line still exceeds width; the first part never moves, nor does a part
        /// after code not wider than one indentation level.
        /// The caller supplies the prefix tokens (modifiers, then keywords) in source order and the name token.
        /// A part sharing the name's line stays: the name and later reductions, such as parameter chopping, come
        /// first. Only prefix boundaries change; already-separated parts and later header parts keep their placement.
        /// </summary>
        /// <example>At baseline 0, continuation 1 and max_line_length = 24:
        /// <code><![CDATA[
        /// // Before:
        /// public abstract partial class
        ///     ExceptionallyLongName;
        /// // After (partial line fits, so abstract stays):
        /// public abstract partial
        ///     class
        ///     ExceptionallyLongName;
        /// // Before (authored break; class stays with the fitting name line):
        /// public abstract partial
        ///     class C;
        /// // After:
        /// public abstract
        ///     partial
        ///     class C;
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatHeaderPrefixForWidth(
            Func<TNode, IReadOnlyList<SyntaxToken>> getPrefix,
            Func<TNode, SyntaxToken> getName,
            uint continuationIndentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            TNode result = node;
            bool changed = false;

            for (int index = getPrefix(result).Count - 1; index > 0; index--)
            {
                IReadOnlyList<SyntaxToken> prefix = getPrefix(result);
                SyntaxToken previous = prefix[index - 1];
                SyntaxToken part = prefix[index];

                if (!previous.Span.ConnectsOnTheSameLineWith(part.Span, result.SyntaxTree, cancellationToken)
                    || part.Span.ConnectsOnTheSameLineWith(getName(result).Span, result.SyntaxTree, cancellationToken)
                    || !result.IsMaxLineLengthExceeded(options, part, cancellationToken)
                    || part.FollowsNarrowLeftPart(options, cancellationToken)
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [previous, part],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            return (result, changed);
        }

        /// <summary>
        /// Moves inline header parts to the header continuation, right to left, one part per step while the line
        /// holding that part still exceeds width at its structural level; the first part never moves. Each moved part
        /// gets its own line; nothing joins a previously moved part. A single-line part after code not wider than one
        /// indentation level stays; a multiline part still moves. The caller re-establishes its structure after
        /// every move, so later measurements see the resulting placement. A part from
        /// <paramref name="getJoiningPart"/>, whose breaks its owners will join, is a single-line part, and the line
        /// it shares is measured as joined.
        /// </summary>
        /// <example>At declaration level 1 and max_line_length = 40 (the ruler marks column 40):
        /// <code><![CDATA[
        /// //                                      ↓
        /// // Before:
        ///     public static ResultWithLongName operator checked -(C value)
        ///         => null;
        /// // After (-(…), checked, then operator move):
        ///     public static ResultWithLongName
        ///         operator
        ///         checked
        ///         -(C value)
        ///         => null;
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatHeaderPartsForWidth(
            Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> getParts,
            Func<TNode, TNode> restructure,
            uint indentCount,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            Func<TNode, SyntaxNode?>? getJoiningPart = null
        )
        {
            TNode result = node;
            bool changed = false;

            for (int index = getParts(result).Count - 1; index > 0; index--)
            {
                IReadOnlyList<SyntaxNodeOrToken> parts = getParts(result);
                SyntaxToken first = parts[index].GetPartFirstToken();
                SyntaxNode? joiningPart = getJoiningPart?.Invoke(result);

                // A multiline part moves even after a narrow left part, so its continuation lines align with its start.
                bool multiline =
                    parts[index].IsNode
                    && parts[index].AsNode() != joiningPart
                    && parts[index].AsNode()!.Span.IsMultiline(result.SyntaxTree, cancellationToken);

                if (!result.CanWrapHeaderPart(
                        first,
                        parts[0].GetPartFirstToken(),
                        joiningPart,
                        options,
                        indentCount,
                        cancellationToken
                    )
                    || (!multiline && first.FollowsNarrowLeftPart(options, cancellationToken))
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [parts[index - 1], parts[index]],
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                result = restructure(result);
                changed = true;
            }

            return (result, changed);
        }

        /// <summary>
        /// Resolves a parameter list's baseline after header parts may have moved: a list whose opener still shares
        /// the first header token's line keeps <paramref name="registeredIndentCount"/>; a moved one continues a
        /// header continuation line, at least one level past <paramref name="indentCount"/>.
        /// </summary>
        /// <example>At declaration level 1, registered list baseline 1:
        /// <code><![CDATA[
        ///     public static int operator +(C a, C b) => 1 + 2;   // 1
        ///     public static
        ///         int
        ///         operator
        ///         +(C a, C b) => 1 + 2;                          // 2
        /// ]]></code></example>
        internal uint GetMovedListIndentCount(
            SyntaxToken firstHeaderToken,
            SyntaxToken opener,
            uint indentCount,
            uint registeredIndentCount,
            CancellationToken cancellationToken
        ) =>
            firstHeaderToken.Span.ConnectsOnTheSameLineWith(opener.Span, node.SyntaxTree, cancellationToken)
                ? registeredIndentCount
                : Math.Max(registeredIndentCount, indentCount + 1);

        /// <summary>
        /// Moves the inline parts of a leading list entry to its continuation, right to left, one part per step while
        /// the line holding that part, measured in the entry's available parent context including a following comma,
        /// still exceeds width. The first part never moves, nor does a part after code not wider than one
        /// indentation level. Only the moved part's boundary changes; part interiors stay with their owners. A part
        /// from <paramref name="getJoiningPart"/>, whose breaks its owners will join, is measured as joined on the
        /// line it shares.
        /// </summary>
        /// <example>At entry level 2, continuation 3 and max_line_length = 48:
        /// <code><![CDATA[
        /// // Before:
        ///         System.Threading.CancellationToken Token,
        ///         ref System.Collections.Specialized.StringCollection,
        /// // After (the second entry follows the narrow ref and stays):
        ///         System.Threading.CancellationToken
        ///             Token,
        ///         ref System.Collections.Specialized.StringCollection,
        /// ]]></code></example>
        internal (TNode Node, bool Changed) ReformatEntryPartsForWidth(
            TNode original,
            Func<TNode, IReadOnlyList<SyntaxNodeOrToken>> getParts,
            uint continuationIndentCount,
            StructuralHonestyIndentationWalker indentationWalker,
            FormattingOptions options,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken,
            Func<TNode, SyntaxNode?>? getJoiningPart = null
        )
        {
            TNode result = node;
            bool changed = false;

            for (int index = getParts(result).Count - 1; index > 0; index--)
            {
                IReadOnlyList<SyntaxNodeOrToken> parts = getParts(result);
                SyntaxToken first = parts[index].GetPartFirstToken();

                (SyntaxToken First, SyntaxToken Last)? joinedRange =
                    getJoiningPart?.Invoke(result) is { } joiningPart
                        ? first.GetJoinedPartLineRange(joiningPart, cancellationToken)
                        : null;

                bool exceeded =
                    joinedRange is { } range
                        ? indentationWalker.IsJoinedMaxLineLengthExceeded(
                            original,
                            result,
                            range.First,
                            range.Last,
                            options
                        )
                        : indentationWalker.IsMaxLineLengthExceeded(original, result, first, options);

                if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, result.SyntaxTree, cancellationToken)
                    || !exceeded
                    || first.FollowsNarrowLeftPart(options, cancellationToken)
                )
                {
                    continue;
                }

                (result, _) =
                    result.ReformatBoundaries(
                        [parts[index - 1], parts[index]],
                        BoundaryLayout.Structural(continuationIndentCount, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                changed = true;
            }

            return (result, changed);
        }

        /// <summary>
        /// Tests only the line that moving this still-inline part can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A <paramref name="joiningPart"/> sharing that line is measured as joined.
        /// </summary>
        /// <example>At declaration level 1 and max_line_length = 30:
        /// <code><![CDATA[
        /// // first = operator, header starts with public:
        ///     public static C operator -(C first, C second) => first;
        /// // Result: true; the line holding operator exceeds 30 at its structural level.
        /// // first = operator (already separated):
        ///     public static C
        ///         operator -(C x) => x;
        /// // Result: false; operator does not share a line with the preceding token.
        /// ]]></code></example>
        private bool CanWrapHeaderPart(
            SyntaxToken first,
            SyntaxToken firstHeader,
            SyntaxNode? joiningPart,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken))
            {
                return false;
            }

            if (joiningPart is not null
                && node.IsJoinedPartLineExceeded(options, first, joiningPart, cancellationToken) is { } joinedExceeded
            )
            {
                return joinedExceeded;
            }

            if (!node.IsMaxLineLengthExceeded(options, first, cancellationToken))
            {
                return false;
            }

            uint lineIndentCount =
                indentCount
                + (
                    firstHeader.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                        ? 0u
                        : 1u
                );

            return node.IsMaxLineLengthExceeded(options, first, lineIndentCount, cancellationToken);
        }
    }

    extension(SyntaxToken token)
    {
        /// <summary>
        /// Tests whether the code before this token on its line is not wider than one indentation level, so moving
        /// the token to a continuation line gains no width. Measures from the line's first token through the
        /// preceding token, including inline spacing and comments between them.
        /// </summary>
        /// <example>With four-space indentation:
        /// <code><![CDATA[
        /// // Token name in: void MethodWithAVeryLongName() { }
        /// // Result: true; "void" is four columns wide.
        /// // Token name in: public void MethodWithAVeryLongName() { }
        /// // Result: false; "public void" is wider than four columns.
        /// // Token int in: ref int value
        /// // Result: true.
        /// ]]></code></example>
        internal bool FollowsNarrowLeftPart(FormattingOptions options, CancellationToken cancellationToken)
        {
            SyntaxToken previous = token.GetPreviousToken();

            if (previous.RawKind == 0
                || !previous.Span.ConnectsOnTheSameLineWith(token.Span, token.SyntaxTree!, cancellationToken)
            )
            {
                return false;
            }

            SyntaxToken lineStart = previous;
            SyntaxToken earlier = previous.GetPreviousToken();

            while (earlier.RawKind != 0
                && earlier.Span.ConnectsOnTheSameLineWith(lineStart.Span, token.SyntaxTree!, cancellationToken)
            )
            {
                lineStart = earlier;
                earlier = earlier.GetPreviousToken();
            }

            return !lineStart.IsSyntaxWidthExceeded(previous, options.IndentSize, options.IndentSize, cancellationToken);
        }

        /// <summary>
        /// Tests whether this token shares the supplied line-leading token's line and starts exactly one
        /// indentation level (<c>indent_size</c> columns) after it, so continuation lines at the next level
        /// align with this token. Measures the syntax width from the line-leading token through the code before
        /// this token; inline tabs count as <c>indent_size</c>. The token's own first-line width is measured the
        /// same way, so a multiline or tab-holding token aligns like any other.
        /// </summary>
        /// <example>With four-space indentation, for the condition's first token and the keyword:
        /// <code><![CDATA[
        /// // if (a            → true; "if (" is four columns wide
        /// // if ("""          → true; a raw string starts like any token
        /// // switch (a        → false; "switch (" is eight columns wide
        /// // if(a             → false; "if(" is three columns wide
        /// ]]></code></example>
        internal bool StartsOneIndentLevelAfter(
            SyntaxToken lineStart,
            FormattingOptions options,
            CancellationToken cancellationToken
        ) =>
            lineStart.Span.ConnectsOnTheSameLineWith(token.Span, token.SyntaxTree!, cancellationToken)
            && lineStart.GetSyntaxWidth(token, options.IndentSize, cancellationToken)
                - token.GetSyntaxWidth(token, options.IndentSize, cancellationToken)
                == options.IndentSize;
    }

    extension(SyntaxNodeOrToken part)
    {
        /// <summary>Returns the token itself, or the node's first token.</summary>
        private SyntaxToken GetPartFirstToken() =>
            part.IsToken
                ? part.AsToken()
                : part.AsNode()!.GetFirstToken();
    }
}
