using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EventDeclarationSyntaxExtensions
{
    extension(EventDeclarationSyntax node)
    {
        /// <summary>
        /// Formats event-owned attribute, header and accessor-list start boundaries, then applies header width
        /// reductions from right to left: the name component, the type, the event keyword and finally modifiers,
        /// one part per step while that part's line is still overlong. The first header part never moves.
        /// Header moves are skipped while a compact accessor list still shares the identifier's line, because
        /// they would only move the intact list below it. Child interiors, including the accessor list, remain
        /// with their own formatters through ordinary rewriter traversal.
        /// </summary>
        /// <example>At declaration level 1 with max_line_length = 18 (<c>private static</c> fits exactly):
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     private static event D VeryLongEventName
        ///     {
        ///         add { }
        ///         remove { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     private static
        ///         event
        ///         D
        ///         VeryLongEventName
        ///     {
        ///         add { }
        ///         remove { }
        ///     }
        /// }
        /// </code></example>
        internal (EventDeclarationSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);
            // Read without a maximum width, like the type: width reductions stay with the header's own steps,
            // which move a later part, such as an initializer, before a part to its left measures its line.
            bool headerPartWillBeMultiline =
                node.HasPartThatWillBeMultiline(
                    node.GetFirstHeaderToken(),
                    node.GetLastToken(),
                    options.WithoutLineLimit(),
                    indentationWalker,
                    cancellationToken
                );

            // A type whose only breaks its owners will join is measured on its joined line.
            bool typeJoins = node.Type.WillJoinToOneLine(options, indentationWalker, cancellationToken);

            (EventDeclarationSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, newLine, headerPartWillBeMultiline, cancellationToken);

            // A compact list's own width expansion belongs to the accessor-list owner; header breaks
            // would only move the intact list below the header.
            if (result.HasCompactAccessorListOnHeaderLine(cancellationToken))
            {
                return (result, changed);
            }

            bool nameChanged = false;

            if (result.CanWrap(result.GetNameToken(), typeJoins, options, indentCount, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatBreakBefore(
                        result.Type,
                        result.GetNameComponent(),
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) =
                    result.ReformatStructure(options, indentCount, newLine, headerPartWillBeMultiline, cancellationToken);
            }

            bool typeChanged = false;

            if (result.CanWrap(result.Type.GetFirstToken(), typeJoins, options, indentCount, cancellationToken))
            {
                (result, typeChanged) =
                    result.ReformatBreakBefore(
                        result.EventKeyword,
                        result.Type,
                        options,
                        indentCount,
                        newLine,
                        cancellationToken
                    );

                (result, _) =
                    result.ReformatStructure(options, indentCount, newLine, headerPartWillBeMultiline, cancellationToken);
            }

            (result, bool prefixChanged) =
                result.ReformatHeaderPrefixForWidth(
                    static current => [.. current.Modifiers, current.EventKeyword],
                    static current => current.Type.GetFirstToken(),
                    indentCount + 1,
                    options,
                    newLine,
                    cancellationToken
                );

            if (prefixChanged)
            {
                (result, _) =
                    result.ReformatStructure(options, indentCount, newLine, headerPartWillBeMultiline, cancellationToken);
            }

            return (result, changed || nameChanged || typeChanged || prefixChanged);
        }

        /// <summary>
        /// Establishes owned header starts, attribute-sequence placement and the accessor-list start before measuring
        /// header width, preserving child interiors. A multiline header or accessor list places the whole list at the
        /// event baseline; a fitting single-line list stays inline. The list moves below when a break remains between
        /// header parts or a part stays multiline (<paramref name="headerPartWillBeMultiline"/>, predicted on the
        /// original declaration), so a break a part's owner joins keeps it inline. Attributes are reconciled after actual placement makes the
        /// declaration multiline.
        /// </summary>
        /// <example>At declaration level 1 with default options:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     [System.Obsolete] public event System.Action E {
        ///         add { }
        ///         remove { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     [System.Obsolete]
        ///     public event System.Action E
        ///     {
        ///         add { }
        ///         remove { }
        ///     }
        /// }
        /// </code></example>
        private (EventDeclarationSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            bool headerPartWillBeMultiline,
            CancellationToken cancellationToken
        )
        {
            (EventDeclarationSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, newLine, cancellationToken);

            (result, bool attributesChanged) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            bool listChanged = false;

            if (result.AccessorList is { } accessorList)
            {
                (result, listChanged) =
                    result.ReformatBoundaries(
                        [result.Identifier, accessorList],
                        BoundaryLayout.Structural(
                            indentCount,
                            headerPartWillBeMultiline
                            || result.HasBreakBetweenDirectParts(
                                result.GetFirstHeaderToken(),
                                accessorList.GetLastToken(),
                                cancellationToken
                            )
                        ),
                        options,
                        newLine,
                        cancellationToken
                    );
            }

            (result, bool attributesReconciled) =
                result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

            return (result, headerChanged || attributesChanged || listChanged || attributesReconciled);
        }

        /// <summary>
        /// Returns the first modifier, or the event keyword without modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: [System.Obsolete] public event System.Action E { add { } remove { } }
        /// // Result: the public keyword token.
        /// // Input: event System.Action E { add { } remove { } }
        /// // Result: the event keyword token.
        /// </code>
        /// </example>
        private SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.EventKeyword;

        /// <summary>
        /// Returns the name component: the explicit-interface specifier when present, otherwise the identifier.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: event System.Action I.E { add { } remove { } }
        /// // Result: the I. specifier node.
        /// // Input: event System.Action E { add { } remove { } }
        /// // Result: the E identifier.
        /// </code>
        /// </example>
        private SyntaxNodeOrToken GetNameComponent() =>
            node.ExplicitInterfaceSpecifier?.AsSyntaxNodeOrToken() ?? node.Identifier;

        /// <summary>
        /// Returns the first token of the name component.
        /// </summary>
        /// <example>
        /// <code>
        /// // Input: event System.Action I.E { add { } remove { } }
        /// // Result: the I token of the specifier.
        /// // Input: event System.Action E { add { } remove { } }
        /// // Result: the E identifier.
        /// </code>
        /// </example>
        private SyntaxToken GetNameToken() =>
            node.ExplicitInterfaceSpecifier?.GetFirstToken() ?? node.Identifier;

        /// <summary>
        /// Checks whether a single-line accessor list still shares the identifier's line.
        /// Observes only the list's exterior span, not its accessors.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        ///     public event System.Action E { add { } remove { } }
        /// // false (multiline list):
        ///     public event System.Action E
        ///     {
        ///         add { }
        ///         remove { }
        ///     }
        /// </code>
        /// </example>
        private bool HasCompactAccessorListOnHeaderLine(CancellationToken cancellationToken) =>
            node.AccessorList is { } accessorList
            && accessorList.Span.IsSingleLine(node.SyntaxTree, cancellationToken)
            && node.Identifier.Span.ConnectsOnTheSameLineWith(
                accessorList.OpenBraceToken.Span,
                node.SyntaxTree,
                cancellationToken
            );

        /// <summary>
        /// Tests only the line that moving this still-inline part can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// When <paramref name="typeJoins"/>, a line the type shares is measured with the type joined.
        /// </summary>
        /// <example>At event baseline 1 with max_line_length = 30:
        /// <code>
        /// // Input: event System.Action IObserver.E; first = IObserver
        /// // Result: true; the 35-character line exceeds 30.
        /// // Input: event System.Action E; first = System
        /// // Result: false; the 25-character line fits.
        /// </code></example>
        private bool CanWrap(
            SyntaxToken first,
            bool typeJoins,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || first.FollowsNarrowLeftPart(options, cancellationToken)
            )
            {
                return false;
            }

            if (typeJoins
                && node.IsJoinedPartLineExceeded(options, first, node.Type, cancellationToken) is { } joinedExceeded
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
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                        ? 0u
                        : 1u
                );

            return node.IsMaxLineLengthExceeded(options, first, lineIndentCount, cancellationToken);
        }

        /// <summary>
        /// Normalizes direct header-part boundaries at one level beyond the event baseline and corrects a separately
        /// placed first header token after attributes. A separated identifier after an explicit-interface specifier
        /// uses one level beyond the specifier's starting line instead. Preserves part interiors, the specifier's
        /// terminal dot and inline spacing.
        /// </summary>
        /// <example>Four-space indentation and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        /// class C : I
        /// {
        ///     event System.Action
        ///         I
        ///             .
        /// Second { add { } remove { } }
        /// }
        /// // After (Changed = true):
        /// class C : I
        /// {
        ///     event System.Action
        ///         I
        ///             .
        ///             Second { add { } remove { } }
        /// }
        /// </code></example>
        private (EventDeclarationSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool headerStartChanged = false;
            SyntaxToken firstHeader = node.GetFirstHeaderToken();

            if (node.AttributeLists.Count > 0 && firstHeader.IsLeading(cancellationToken))
            {
                // Declaration-leading trivia belongs to the attributes. Correct a separately
                // placed header token without altering attribute placement or exterior gaps.
                (SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                    firstHeader.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                if (leadingChanged)
                {
                    node = node.ReplaceToken(firstHeader, firstHeader.WithLeadingTrivia(leadingTrivia));
                    headerStartChanged = true;
                }
            }

            List<SyntaxNodeOrToken> parts =
                [
                    .. node.Modifiers,
                    node.EventKeyword,
                    node.Type,
                    node.GetNameComponent()
                ];

            (EventDeclarationSyntax newNode, bool changed) =
                node.ReformatBoundaries(
                    parts,
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            node = newNode;

            if (node.ExplicitInterfaceSpecifier is null)
            {
                return (node, changed || headerStartChanged);
            }

            // The specifier's starting line is the event line or an ordinary continuation line.
            uint specifierIndentCount =
                indentCount
                + (
                    node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(
                        node.ExplicitInterfaceSpecifier.GetFirstToken().Span,
                        node.SyntaxTree,
                        cancellationToken
                    )
                        ? 0u
                        : 1u
                );

            (newNode, bool identifierChanged) =
                node.ReformatBoundaries(
                    [node.ExplicitInterfaceSpecifier, node.Identifier],
                    BoundaryLayout.Structural(indentCount: specifierIndentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            return (newNode, changed || headerStartChanged || identifierChanged);
        }

        /// <summary>
        /// Breaks before <paramref name="next"/> at header-continuation indentation, preserving both parts' interiors.
        /// An explicit-interface specifier moves with the identifier as one name component.
        /// </summary>
        /// <example>With previous = the type, next = the name component, and <c>indentCount = 1</c>:
        /// <code>
        /// // Before:
        ///     event System.Action I.E { add { } remove { } }
        /// // After (Changed = true):
        ///     event System.Action
        ///         I.E { add { } remove { } }
        /// </code></example>
        private (EventDeclarationSyntax Node, bool Changed) ReformatBreakBefore(
            SyntaxNodeOrToken previous,
            SyntaxNodeOrToken next,
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [previous, next],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );
    }

    extension(EventDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this event declaration's own parts to the separators of Roslyn's default C#
        /// formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  event  D  E  { add { } remove { } }
        /// // After:
        /// [A][B(false)] event D E { add { } remove { } }
        /// ]]></code></example>
        internal (EventDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this event declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.EventKeyword) => InlineSeparator.Space,
                _ when left.Is(node.Type) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when left.Is(node.ExplicitInterfaceSpecifier) => InlineSeparator.None,
                _ when right.Is(node.EventKeyword) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
