namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Describes the target placement and trivia contract selected by a syntax owner for two adjacent parts.
/// Named layouts keep comment attachment and blank-line preservation tied to their structural roles.
/// </summary>
/// <remarks>
/// Indentation levels are supplied by the owner; this value neither inspects syntax nor resolves baselines.
/// Required breaks supplement authored breaks and common comment-placement rules; false never requests joining.
/// Examples use four-space indentation and show both trivia results applied after calling
/// ReformatBoundaryTrivia for only the identified pair of adjacent parts.
/// </remarks>
internal readonly struct BoundaryLayout
{
    private readonly BoundaryKind _kind;

    internal uint CodeIndent { get; }
    internal uint CommentIndent { get; }
    internal bool BreakRequired { get; }
    internal bool BreakAfterMultilineComment => _kind != BoundaryKind.Attached;
    internal bool HasFollowingCode => _kind != BoundaryKind.FileEnd;

    private BoundaryLayout(BoundaryKind kind, uint codeIndent, uint commentIndent, bool breakRequired)
    {
        _kind = kind;
        CodeIndent = codeIndent;
        CommentIndent = commentIndent;
        BreakRequired = breakRequired;
    }

    /// <summary>
    /// Header, body-start, arrow/expression, or method-semicolon placement: remove structural gaps and place code
    /// below multiline comments. Standalone comments use the following code's indentation.
    /// </summary>
    /// <example>
    /// <c>Structural(indentCount: 1, breakRequired: false)</c>, from the header's <c>)</c> to the body.
    /// The trailing multiline comment requires a break before the body; its interior stays unchanged.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M() /* header
    ///                 note */ { }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M() /* header
    ///                 note */
    ///     { }
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout Structural(uint indentCount, bool breakRequired) =>
        new(BoundaryKind.Structural, indentCount, indentCount, breakRequired);

    /// <summary>
    /// Attached list-part placement: remove structural gaps while allowing code
    /// on a trailing multiline comment's final line. Standalone comments still require separation.
    /// </summary>
    /// <example>
    /// <c>Attached(indentCount: 1, breakRequired: false)</c>, from the expression's <c>0</c> to its semicolon.
    /// These are helper-only examples, not accepted method layouts: method semicolons use Structural.
    /// A standalone guarding comment uses the supplied baseline and places the following token below it.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     int M() =&gt; 0
    ///
    ///         /* terminator */ ;
    /// }
    /// // After:
    /// class C
    /// {
    ///     int M() =&gt; 0
    ///     /* terminator */
    ///     ;
    /// }
    /// </code>
    /// With the same layout, a trailing multiline comment permits the semicolon to stay inline
    /// after its final line. Neither trivia side changes.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     int M() =&gt; 0 /* result
    ///                      note */;
    /// }
    /// // After (unchanged):
    /// class C
    /// {
    ///     int M() =&gt; 0 /* result
    ///                      note */;
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout Attached(uint indentCount, bool breakRequired) =>
        new(BoundaryKind.Attached, indentCount, indentCount, breakRequired);

    /// <summary>Retains code placement and gap policy while selecting a distinct standalone-comment baseline.</summary>
    internal BoundaryLayout WithCommentIndent(uint indentCount) =>
        new(_kind, CodeIndent, indentCount, BreakRequired);

    /// <summary>
    /// Places the first statement below the opening brace. Remove brace-adjacent gaps,
    /// preserving grouping beyond the first directive; comments use statement indentation.
    /// </summary>
    /// <example>
    /// <c>BlockStart(indentCount: 2)</c>, from <c>{</c> to <c>return</c>.
    /// Remove the gap before the directive, retaining the gap inside its region.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///
    /// #region Work
    ///
    /// return;
    /// #endregion
    ///     }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    /// #region Work
    ///
    ///         return;
    /// #endregion
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout BlockStart(uint indentCount) =>
        new(
            BoundaryKind.BlockStart,
            indentCount,
            indentCount,
            breakRequired: true
        );

    /// <summary>
    /// Places a subsequent statement on its own line, preserving inter-statement grouping.
    /// Comments use the following statement's indentation.
    /// </summary>
    /// <example>
    /// <c>BetweenStatements(indentCount: 2)</c>, from the invocation's semicolon to <c>return</c>.
    /// Correct comment and statement indentation while retaining both authored blank lines.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         System.Console.WriteLine(1);
    ///
    /// // Done.
    ///
    /// return;
    ///     }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         System.Console.WriteLine(1);
    ///
    ///         // Done.
    ///
    ///         return;
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout BetweenStatements(uint indentCount) =>
        new(
            BoundaryKind.BetweenStatements,
            indentCount,
            indentCount,
            breakRequired: true
        );

    /// <summary>
    /// Preserves authored grouping between entries or attribute lists, correcting indentation
    /// without requiring a break unless selected by the owner. Never joins separated code.
    /// </summary>
    /// <example>
    /// With indentCount = 1 and breakRequired = false, at the attribute / comma boundary:
    /// <code><![CDATA[
    /// // Before:
    /// [
    ///     A
    ///
    /// , B
    /// ]
    /// // After this boundary alone:
    /// [
    ///     A
    ///
    ///     , B
    /// ]
    /// ]]></code>
    /// </example>
    internal static BoundaryLayout Grouped(uint indentCount, bool breakRequired) =>
        new(
            BoundaryKind.BetweenStatements,
            indentCount,
            indentCount,
            breakRequired
        );

    /// <summary>
    /// Reindents standalone file-end comments while preserving trailing gaps and final-newline presence.
    /// The end-of-file token introduces no code-line separator.
    /// </summary>
    /// <example>
    /// FileEnd(0), with no final newline in either input or output:
    /// <code>
    /// // Before:
    /// class C { }
    ///     // Done.
    /// // After:
    /// class C { }
    /// // Done.
    /// </code>
    /// </example>
    internal static BoundaryLayout FileEnd(uint indentCount) =>
        new(BoundaryKind.FileEnd, indentCount, indentCount, breakRequired: false);

    /// <summary>
    /// Places the closing brace below the last statement, with separately resolved comment indentation.
    /// Remove brace-adjacent gaps while preserving grouping up to the last directive.
    /// </summary>
    /// <example>
    /// <c>BlockEnd(codeIndent: 1, commentIndent: 2)</c>, from the return statement's semicolon to <c>}</c>.
    /// Retain the region's interior gap, remove gaps after it, and indent the closing comment inside the block.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M()
    ///     {
    /// #region Work
    ///         return;
    ///
    /// #endregion
    ///
    /// // Done.
    ///
    /// }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    /// #region Work
    ///         return;
    ///
    /// #endregion
    ///         // Done.
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout BlockEnd(uint codeIndent, uint commentIndent) =>
        new(
            BoundaryKind.BlockEnd,
            codeIndent,
            commentIndent,
            breakRequired: true
        );

    /// <summary>
    /// Formats a statement-free interior, applying both brace-edge rules in one operation.
    /// Only grouping between directives survives; the owner decides whether the closing brace must break.
    /// </summary>
    /// <example>
    /// <c>EmptyBlock(codeIndent: 1, commentIndent: 2, breakRequired: true)</c>, from <c>{</c> to <c>}</c>.
    /// Remove gaps at both brace edges while retaining grouping inside the region and indenting its comment.
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///
    /// #region Notes
    ///
    /// // Nothing to run.
    ///
    /// #endregion
    ///
    ///     }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    /// #region Notes
    ///
    ///         // Nothing to run.
    ///
    /// #endregion
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static BoundaryLayout EmptyBlock(uint codeIndent, uint commentIndent, bool breakRequired) =>
        new(BoundaryKind.EmptyBlock, codeIndent, commentIndent, breakRequired);

    /// <summary>
    /// Determines whether a whitespace run retains its authored blank lines at the next trivia's index.
    /// Directive indices partition a block edge so trimming cannot reach into protected interior grouping.
    /// </summary>
    /// <remarks>
    /// Indices refer to the joined trailing/leading trivia sequence. Position equals its count for the final
    /// run before code; a directive index of -1 means none exists. Directive contents are always preserved.
    /// </remarks>
    /// <example>
    /// With firstDirective = 2 and lastDirective = 6:
    /// EmptyBlock preserves a run at position 4 (true), but trims runs at positions 2 and 7 (false).
    /// BlockStart also preserves position 7; BlockEnd also preserves position 2.
    /// BetweenStatements always returns true; Structural and Attached always return false.
    /// </example>
    internal bool PreservesBlankLines(int position, int firstDirective, int lastDirective) =>
        _kind switch
        {
            BoundaryKind.BetweenStatements
            or BoundaryKind.FileEnd
                => true,

            BoundaryKind.BlockStart => firstDirective >= 0 && position > firstDirective,
            BoundaryKind.BlockEnd => lastDirective >= 0 && position <= lastDirective,

            BoundaryKind.EmptyBlock =>
                firstDirective >= 0
                && position > firstDirective
                && position <= lastDirective,

            _ => false
        };

    private enum BoundaryKind
    {
        Structural,
        Attached,
        BlockStart,
        BetweenStatements,
        FileEnd,
        BlockEnd,
        EmptyBlock
    }
}
