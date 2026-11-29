using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class LocalFunctionStatementSyntaxExtensions
{
    extension(LocalFunctionStatementSyntax node)
    {
        /// <summary>
        /// Formats local-function-owned header, attribute, constraint-start, body-start and terminator boundaries
        /// like a method. Applies body and section width reductions, then moves the name, the return type and
        /// modifiers after the first one, right to left, as needed. A bodyless local function keeps its name with
        /// the return type (<c>static extern</c> / <c>int Local();</c>), because a name alone on its line does not parse.
        /// A fitting prefix through a compact nonempty parameter opener leaves header placement unchanged
        /// for the parameter owner's independent chopping; it does not force or remember that chopping.
        /// The containing block owns the statement start; child interiors run only through ordinary traversal.
        /// </summary>
        /// <example>At statement level 2, with max_line_length = 18 and default indentation:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         static void LocalWithAVeryLongName() { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         static
        ///             void
        ///             LocalWithAVeryLongName()
        ///         { }
        ///     }
        /// }
        /// </code></example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            // Read on the registered node, without a maximum width: a type whose only breaks its owners will join
            // keeps the header together, and width reductions stay with the header's own steps.
            bool typeStaysMultiline =
                node.ReturnType.StaysMultiline(
                    new FormattingOptions(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding),
                    indentationWalker,
                    cancellationToken
                );
            uint parameterListIndentCount = indentationWalker.GetIndentCount(node.ParameterList);

            (LocalFunctionStatementSyntax result, bool changed) =
                node.ReformatStructure(options, indentCount, typeStaysMultiline, parameterListIndentCount, newLine, cancellationToken);

            (result, bool sectionChanged) =
                result.ReformatConstraintSectionForWidth(
                    result.ConstraintClauses,
                    result.GetSectionIndentCount(indentCount, cancellationToken),
                    options,
                    newLine,
                    cancellationToken
                );

            if (sectionChanged)
            {
                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, parameterListIndentCount, newLine, cancellationToken);
            }

            if (result.ParameterList.FitsAfterParameterChopping(
                    result,
                    result.GetFirstHeaderToken(),
                    options,
                    indentCount,
                    cancellationToken
                )
            )
            {
                return (result, changed || sectionChanged);
            }

            bool nameChanged = false;

            // Without a body, the parser reads a name on its own line as a separate statement, so the return type
            // moves with the name instead.
            bool hasBody = result.Body is not null || result.ExpressionBody is not null;

            if (hasBody && result.CanWrap(result.Identifier, options, indentCount, cancellationToken))
            {
                (result, nameChanged) =
                    result.ReformatNamePlacement(options, indentCount, newLine, cancellationToken);

                // The parameter list now continues the moved name's line, one level in.
                if (nameChanged)
                {
                    parameterListIndentCount = indentCount + 1;
                }

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, parameterListIndentCount, newLine, cancellationToken);
            }

            bool returnTypeChanged = false;

            if (result.Modifiers.Count > 0
                && result.CanWrap(result.ReturnType.GetFirstToken(), options, indentCount, cancellationToken)
            )
            {
                (result, returnTypeChanged) =
                    result.ReformatReturnTypePlacement(options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, parameterListIndentCount, newLine, cancellationToken);
            }

            bool modifiersChanged = false;

            // Modifiers wrap only once the return type no longer shares the first header line.
            bool returnTypeSeparated =
                result.Modifiers.Count > 0
                && !result.Modifiers[result.Modifiers.Count - 1]
                    .Span
                    .ConnectsOnTheSameLineWith(result.ReturnType.GetFirstToken().Span, result.SyntaxTree, cancellationToken);

            for (int index = result.Modifiers.Count - 1; returnTypeSeparated && index > 0; index--)
            {
                if (!result.CanWrap(result.Modifiers[index], options, indentCount, cancellationToken))
                {
                    continue;
                }

                (result, _) =
                    result.ReformatModifierPlacement(index, options, indentCount, newLine, cancellationToken);

                (result, _) = result.ReformatStructure(options, indentCount, typeStaysMultiline, parameterListIndentCount, newLine, cancellationToken);
                modifiersChanged = true;
            }

            return (result, changed || sectionChanged || nameChanged || returnTypeChanged || modifiersChanged);
        }

        /// <summary>
        /// Establishes owned starts and terminators before measuring width, preserving child interiors.
        /// Places the whole block or arrow clause without formatting its interior; attributes are reconciled
        /// after actual body placement makes the local function multiline. A compact arrow clause moves intact
        /// when its current line exceeds the limit; an already separated expression keeps its clause placement.
        /// </summary>
        /// <example>At statement level 2 with default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         void Local<T>()
        /// where T : class { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         void Local<T>()
        ///             where T : class
        ///         { }
        ///     }
        /// }
        /// ]]></code></example>
        private (LocalFunctionStatementSyntax Node, bool Changed) ReformatStructure(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            uint parameterListIndentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            (LocalFunctionStatementSyntax result, bool headerChanged) =
                node.ReformatHeader(options, indentCount, typeStaysMultiline, newLine, cancellationToken);

            bool terminatorChanged = false;

            if (result.Body is null)
            {
                (result, terminatorChanged) =
                    result.ReformatSemicolonBoundary(options, indentCount, newLine, cancellationToken);
            }

            (result, bool attributesChanged) =
                result.ReformatAttributePlacement(options, indentCount, newLine, cancellationToken);

            bool bodyChanged = false;

            if (result.Body is not null)
            {
                bool separate =
                    result.HasMultilineHeaderOrBody(cancellationToken)
                    || result.IsMaxLineLengthExceeded(options, result.Body.GetFirstToken(), cancellationToken);

                (result, bodyChanged) =
                    result.ReformatBodyPlacement(options, indentCount, separate, newLine, cancellationToken);
            }
            else if (result.ExpressionBody is not null)
            {
                // An already separated expression belongs to the clause's interior layout.
                // Move a compact clause intact before considering earlier header boundaries.
                // After a multiline signature, it continues the line where the parameter list starts.
                bool multilineSignature = result.HasMultilineSignature(cancellationToken);

                bool separate =
                    result.HasExpandedConstraintSection(cancellationToken)
                    || (
                        result.ExpressionBody.Span.IsSingleLine(result.SyntaxTree, cancellationToken)
                        && (
                            multilineSignature
                            || result.IsMaxLineLengthExceeded(options, result.ExpressionBody.GetFirstToken(), cancellationToken)
                        )
                    );

                (result, bodyChanged) =
                    result.ReformatExpressionBodyPlacement(
                        options,
                        multilineSignature ? parameterListIndentCount : indentCount,
                        separate,
                        newLine,
                        cancellationToken
                    );

                // A parameter list whose line still exceeds once the arrow moves will chop as a child, so the arrow
                // already continues the line where the list starts.
                if (!multilineSignature
                    && result.ParameterList.Parameters.Count > 0
                    && result.ParameterList.OpenParenToken.IsMaxLineLengthExceeded(options, cancellationToken)
                )
                {
                    (result, bool predictedChanged) =
                        result.ReformatExpressionBodyPlacement(
                            options,
                            parameterListIndentCount,
                            result.ExpressionBody!.Span.IsSingleLine(result.SyntaxTree, cancellationToken),
                            newLine,
                            cancellationToken
                        );

                    bodyChanged |= predictedChanged;
                }
            }

            (result, bool attributesReconciled) =
                result.ReformatAttributePlacement(options, indentCount, newLine, cancellationToken);

            return (
                result,
                headerChanged
                    || terminatorChanged
                    || attributesChanged
                    || bodyChanged
                    || attributesReconciled
            );
        }

        /// <summary>Resolves clause starts one level beyond the current name's baseline.</summary>
        /// <example>At statement level 2, an inline name gives section level 3; a continued name gives level 4.</example>
        private uint GetSectionIndentCount(uint indentCount, CancellationToken cancellationToken) =>
            indentCount
            + (
                node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken)
                    ? 1u
                    : 2u
            );

        /// <summary>
        /// Tests only the line that moving this still-inline component can shorten, at its structural header level.
        /// Excess authored indentation is not header-width pressure; code and interior spacing remain measured.
        /// A component after code not wider than one indentation level stays, since moving it gains no width.
        /// </summary>
        /// <example>An overlong name line returns true; an over-indented otherwise fitting line returns false.</example>
        private bool CanWrap(
            SyntaxToken first,
            FormattingOptions options,
            uint indentCount,
            CancellationToken cancellationToken
        )
        {
            if (!first.GetPreviousToken().Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                || !node.IsMaxLineLengthExceeded(options, first, cancellationToken)
                || first.FollowsNarrowLeftPart(options, cancellationToken)
            )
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
        /// Returns the first modifier, or the first return-type token when there are no modifiers; skips attributes.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input local function: [System.Obsolete] static void Local() { }
        /// // Result: the static keyword token.
        /// // Input local function: int Local() => 0;
        /// // Result: the int keyword token.
        /// ]]></code>
        /// </example>
        internal SyntaxToken GetFirstHeaderToken() =>
            node.Modifiers.Count > 0
                ? node.Modifiers[0]
                : node.ReturnType.GetFirstToken();

        /// <summary>
        /// Places the whole attribute sequence at the statement baseline, including the declaration-multiline trigger.
        /// Observes the header-through-terminator span, classifying the parameter list as after its own empty join;
        /// changes only exterior attribute boundaries. Attribute interiors, grouping, other header boundaries,
        /// and body placement remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and indentCount = 2; the containing block has placed the statement:
        /// <code>
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete] void Local()
        ///         { }
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         [System.Obsolete]
        ///         void Local()
        ///         { }
        ///     }
        /// }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatAttributePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatAttributeSequence(
                options,
                indentCount,
                newLine,
                cancellationToken,
                node.AttributeLists.Count > 0
                    ? node.HasMultilineHeaderOrBody(cancellationToken)
                    : null
            );

        /// <summary>
        /// Checks whether the source span from the first header token through the terminator crosses lines,
        /// classifying the parameter list and constraints as after their own joins.
        /// Excludes attributes and trivia after the terminator; does not predict future child expansion.
        /// </summary>
        /// <example>
        /// <code>
        /// // true:
        /// void Local()
        /// { }
        /// // false:
        /// void Local() { }
        /// // false: the empty parameter interior joins on its own
        /// void Local(
        /// ) { }
        /// </code>
        /// </example>
        internal bool HasMultilineHeaderOrBody(CancellationToken cancellationToken)
        {
            TextSpan span = TextSpan.FromBounds(node.GetFirstHeaderToken().SpanStart, node.Span.End);

            return span.IsMultilineAfterJoins(
                node.ParameterList,
                node.ConstraintClauses,
                node.SyntaxTree,
                cancellationToken
            );
        }

        /// <summary>
        /// Checks whether any constraint's <c>where</c> keyword starts on a different line from its preceding code token.
        /// Comments between those tokens do not hide an authored constraint-section break.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // true:
        /// void Local<T>()
        ///     where T : class { }
        /// // false:
        /// void Local<T>() where T : class { }
        /// ]]></code>
        /// </example>
        internal bool HasExpandedConstraintSection(CancellationToken cancellationToken) =>
            node.ConstraintClauses.Any(
                clause =>
                    !clause.WhereKeyword
                        .GetPreviousToken()
                        .Span
                        .ConnectsOnTheSameLineWith(
                            clause.WhereKeyword.Span,
                            node.SyntaxTree,
                            cancellationToken
                        )
            );

        /// <summary>
        /// Joins whitespace-separated type-parameter and parameter openers, normalizes direct header-component
        /// boundaries and places constraint clauses as one section.
        /// Preserves component interiors and inline spacing; does not format parameter-list interiors or move the body.
        /// Multiline ordinary return types separate from modifiers and the name; RefType retains its authored
        /// host-relative keyword layout. Only type exterior trivia changes.
        /// </summary>
        /// <remarks>
        /// Ordinary continuations use <paramref name="indentCount"/> plus one. Constraint expansion follows
        /// authored breaks, preceding header or clause shape, or clause count; width processing is a separate step.
        /// </remarks>
        /// <example>
        /// Four-space indentation and <c>indentCount = 2</c>:
        /// <code>
        /// // Before:
        ///         static
        /// void Local() { }
        /// // After (Changed = true; body placement is a separate operation):
        ///         static
        ///             void Local() { }
        /// </code>
        /// </example>
        /// <example>At local-function level 2, with a preformatted type interior:
        /// <code><![CDATA[
        /// // Before:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         static System.Collections.Generic.List<
        ///                 int
        ///             > Local() => null;
        ///     }
        /// }
        /// // After:
        /// class C
        /// {
        ///     void M()
        ///     {
        ///         static
        ///             System.Collections.Generic.List<
        ///                 int
        ///             >
        ///             Local() => null;
        ///     }
        /// }
        /// ]]></code></example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatHeader(
            FormattingOptions options,
            uint indentCount,
            bool typeStaysMultiline,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool headerStartChanged = false;
            SyntaxToken firstHeader = node.GetFirstHeaderToken();

            if (node.AttributeLists.Count > 0 && firstHeader.IsLeading(cancellationToken))
            {
                // Statement-leading trivia belongs to the attributes. Correct a separately
                // placed header token without altering attribute placement or exterior gaps.
                (SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                    firstHeader.ReformatLeadingTrivia(options, indentCount, newLine, cancellationToken);

                if (leadingChanged)
                {
                    node = node.ReplaceToken(firstHeader, firstHeader.WithLeadingTrivia(leadingTrivia));
                    headerStartChanged = true;
                }
            }

            (node, bool typeParametersJoined) =
                node.JoinListOpener(node.Identifier, node.TypeParameterList, cancellationToken);

            (node, bool parametersJoined) =
                node.JoinListOpener(
                    node.TypeParameterList?.GreaterThanToken ?? node.Identifier,
                    node.ParameterList,
                    cancellationToken
                );

            headerStartChanged |= typeParametersJoined || parametersJoined;

            List<SyntaxNodeOrToken> components = [.. node.Modifiers, node.ReturnType, node.Identifier];

            if (node.TypeParameterList is not null)
            {
                components.Add(node.TypeParameterList);
            }

            components.Add(node.ParameterList);

            (LocalFunctionStatementSyntax newNode, bool changed) =
                node.ReformatBoundaries(
                    components,
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            node = newNode;
            changed |= headerStartChanged;

            if (node.ReturnType is not RefTypeSyntax
                && typeStaysMultiline
            )
            {
                List<SyntaxNodeOrToken> typeComponents = [];

                if (node.Modifiers.Count > 0)
                {
                    typeComponents.Add(node.Modifiers.Last());
                }

                typeComponents.Add(node.ReturnType);
                typeComponents.Add(node.Identifier);

                (newNode, bool typeChanged) =
                    node.ReformatBoundaries(
                        typeComponents,
                        BoundaryLayout.Structural(indentCount + 1, breakRequired: true),
                        options,
                        newLine,
                        cancellationToken
                    );

                node = newNode;
                changed |= typeChanged;
            }

            if (node.ConstraintClauses.Count == 0)
            {
                return (node, changed);
            }

            // Normalize the preceding header first: introduced comment breaks also require expansion.
            // Every clause shares the name's continuation baseline; interiors remain delegated.
            bool continuedName =
                !node.GetFirstHeaderToken().Span.ConnectsOnTheSameLineWith(node.Identifier.Span, node.SyntaxTree, cancellationToken);

            (newNode, bool constraintsChanged) =
                node.ReformatConstraintSection(
                    node.ConstraintClauses,
                    node.GetFirstHeaderToken(),
                    node.ParameterList,
                    indentCount + (continuedName ? 2u : 1u),
                    options,
                    newLine,
                    cancellationToken,
                    node.ParameterList
                );

            return (newNode, changed || constraintsChanged);
        }

        /// <summary>
        /// Breaks before the name at one level beyond the statement baseline.
        /// Return-type and attached-list interiors remain unchanged.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 2</c>:
        /// <code>
        /// // Before:
        ///         static void Local() { }
        /// // After applying this operation alone (Changed = true):
        ///         static void
        ///             Local() { }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatNamePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.ReturnType, node.Identifier],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Breaks between the final modifier and the return type at header-continuation indentation.
        /// Returns the original local function with <c>Changed = false</c> when no modifier precedes the type.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 2</c>:
        /// <code>
        /// // Before:
        ///         static void Local() { }
        /// // After applying this operation alone (Changed = true):
        ///         static
        ///             void Local() { }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatReturnTypePlacement(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.Modifiers.Count == 0
                ? (node, false)
                : node.ReformatBoundaries(
                    [node.Modifiers.Last(), node.ReturnType],
                    BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Breaks before the modifier at <paramref name="index"/> at header-continuation indentation.
        /// Callers never pass the first modifier, which keeps the statement's first line.
        /// </summary>
        /// <example>
        /// With <c>index = 1</c>, four-space indentation and <c>indentCount = 2</c>:
        /// <code>
        /// // Before:
        ///         static async
        ///             void Run() { }
        /// // After applying this operation alone (Changed = true):
        ///         static
        ///             async
        ///             void Run() { }
        /// </code>
        /// </example>
        private (LocalFunctionStatementSyntax Node, bool Changed) ReformatModifierPlacement(
            int index,
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.Modifiers[index - 1], node.Modifiers[index]],
                BoundaryLayout.Structural(indentCount: indentCount + 1, breakRequired: true),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Places the immediate block child and applies both exterior edges of the header/body boundary.
        /// Block interiors remain unchanged and are formatted separately by the block owner.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, statement level 2 and default indentation:
        /// <code>
        /// // Before:
        ///         void Local() { }
        /// // After (Changed = true):
        ///         void Local()
        ///         { }
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.GetLastHeaderSyntaxNode().AsSyntaxNodeOrToken(), node.Body ?? throw new InvalidOperationException()],
                BoundaryLayout.Structural(indentCount, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Places the immediate arrow-clause child and applies both exterior edges of the header/body boundary.
        /// Leaves the clause interior, including its arrow/expression boundary, unchanged.
        /// </summary>
        /// <example>
        /// With <c>newLineRequired = true</c>, statement level 2 and default indentation:
        /// <code>
        /// // Before:
        ///         int Local() =&gt; 0;
        /// // After (Changed = true):
        ///         int Local()
        ///             =&gt; 0;
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatExpressionBodyPlacement(
            FormattingOptions options,
            uint indentCount,
            bool newLineRequired,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatBoundaries(
                [node.GetLastHeaderSyntaxNode().AsSyntaxNodeOrToken(), node.ExpressionBody ?? throw new InvalidOperationException()],
                BoundaryLayout.Structural(indentCount + 1, newLineRequired),
                options,
                newLine,
                cancellationToken
            );

        /// <summary>
        /// Normalizes the boundary from an expression body or an extern local function's final header part
        /// to its semicolon. Places the semicolon below trailing multiline comments at the statement baseline;
        /// otherwise preserves authored placement. Preserves child interiors, code-attached comment interiors,
        /// and semicolon trailing trivia.
        /// </summary>
        /// <example>
        /// Four-space indentation and <c>indentCount = 2</c>:
        /// <code>
        /// // Before:
        ///         int Local() =&gt; 0
        ///
        ///             ;
        /// // After (Changed = true):
        ///         int Local() =&gt; 0
        ///         ;
        /// </code>
        /// </example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) ReformatSemicolonBoundary(
            FormattingOptions options,
            uint indentCount,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken precedingToken =
                node.ExpressionBody?.GetLastToken() ?? node.GetLastHeaderSyntaxNode().GetLastToken();

            (SyntaxTriviaList trailingTrivia, bool trailingChanged, SyntaxTriviaList leadingTrivia, bool leadingChanged) =
                precedingToken.ReformatBoundaryTrivia(
                    node.SemicolonToken,
                    // A standalone terminator closes the local function at its statement baseline.
                    BoundaryLayout.Structural(indentCount: indentCount, breakRequired: false),
                    options,
                    newLine,
                    cancellationToken
                );

            // Both edges belong to the local function. Only the preceding child's exterior trivia is replaced;
            // its interior and the semicolon's trailing comments keep their authored layout.
            if (trailingChanged)
            {
                node = node.ReplaceToken(precedingToken, precedingToken.WithTrailingTrivia(trailingTrivia));
            }

            if (leadingChanged)
            {
                node = node.WithSemicolonToken(node.SemicolonToken.WithLeadingTrivia(leadingTrivia));
            }

            return (node, trailingChanged || leadingChanged);
        }

        /// <summary>
        /// Returns the final immediate constraint clause, or the parameter list when no constraint exists.
        /// Its exterior last token supplies the body/terminator boundary without inspecting clause interiors.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// // Input local function: void Local<T>() where T : class, new() { }
        /// // Result: the whole where T : class, new() clause.
        /// // Input local function: void Local(int value) { }
        /// // Result: the (int value) parameter-list node.
        /// ]]></code>
        /// </example>
        internal SyntaxNode GetLastHeaderSyntaxNode() =>
            (SyntaxNode?)node.ConstraintClauses.LastOrDefault() ?? node.ParameterList;
    }

    extension(LocalFunctionStatementSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this local function statement's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B]  static  @C  @F <T> ()  where T : class  => null ;
        /// // After:
        /// [A][B] static @C @F<T>() where T : class => null;
        /// ]]></code></example>
        internal (LocalFunctionStatementSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this local function statement's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                // Before the base list and constraint arms, which would space the gap after them.
                _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ReturnType) => InlineSeparator.Space,
                _ when left.Is(node.Identifier) => InlineSeparator.None,
                _ when left.Is(node.ExpressionBody) => InlineSeparator.None,
                _ when left.Is(node.TypeParameterList) => InlineSeparator.None,
                _ when left.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.Is(node.ExpressionBody) => InlineSeparator.Space,
                _ when right.Is(node.ReturnType) => InlineSeparator.Space,
                _ when right.Is(node.Body) => InlineSeparator.Space,
                _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
