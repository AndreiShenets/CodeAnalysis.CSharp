<#
.SYNOPSIS
    Regenerates tests/PerfBaseline/counters.patch from a clean src/.

.DESCRIPTION
    Minimal counters for facts dotTrace cannot show (branch outcomes, loop iterations, which tree a text query
    hits); call counts and times come from dotTrace Tracing / Sampling. The exact-text edits below add them,
    PerfCounters.cs.template becomes src/CodeAnalysis.CSharp/PerfCounters.cs, git diff writes the patch and
    src/ is restored to HEAD. An edit whose anchor is missing fails loudly: update the anchor and rerun.
#>
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
Set-Location $repoRoot

if (git status --porcelain -- src) {
    throw 'src/ must be clean before generating the patch.'
}

$counters = 'global::AndreiShenets.CodeAnalysis.CSharp.PerfCounters'

function Edit-Source([string]$Path, [string]$Old, [string]$New) {
    $Old = $Old -replace "`r`n", "`n"
    $New = $New -replace "`r`n", "`n"
    $full = Join-Path $repoRoot $Path
    $text = [System.IO.File]::ReadAllText($full)
    $index = $text.IndexOf($Old, [System.StringComparison]::Ordinal)

    if ($index -lt 0 -or $text.IndexOf($Old, $index + 1, [System.StringComparison]::Ordinal) -ge 0) {
        throw "Anchor not found exactly once in ${Path}:`n$Old"
    }

    $bom = [System.IO.File]::ReadAllBytes($full)[0] -eq 0xEF
    [System.IO.File]::WriteAllText($full, $text.Replace($Old, $New), [System.Text.UTF8Encoding]::new($bom))
}

try {
    $sh = 'src/CodeAnalysis.CSharp/StructuralHonesty.cs'

    # AnalyzeTree / Fix: count calls and remember the original and annotated trees for text-query attribution.
    Edit-Source $sh @'
        cancellationToken.ThrowIfCancellationRequested();

        if (root.ContainsParserErrors()
'@ @"
        cancellationToken.ThrowIfCancellationRequested();
        $counters.Hit(ref $counters.AnalyzeTreeCalls);
        SyntaxTree perfOriginalTree = root.SyntaxTree;

        if (root.ContainsParserErrors()
"@

    Edit-Source $sh @'
        StructuralHonestySyntaxRewriter rewriter =
            new(root, options.ToFormattingOptions(), cancellationToken)
'@ @"
        $counters.SetTrees(perfOriginalTree, root.SyntaxTree);

        StructuralHonestySyntaxRewriter rewriter =
            new(root, options.ToFormattingOptions(), cancellationToken)
"@

    Edit-Source $sh @'
        SyntaxNode annotated =
            node.AnnotateStaticPaths(semanticModel, cancellationToken)
                .AnnotateFrozen(semanticModel, cancellationToken);

        StructuralHonestySyntaxRewriter rewriter = annotated.CreateRewriter(options, cancellationToken);
'@ @"
        $counters.Hit(ref $counters.FixCalls);

        SyntaxNode annotated =
            node.AnnotateStaticPaths(semanticModel, cancellationToken)
                .AnnotateFrozen(semanticModel, cancellationToken);

        $counters.SetTrees(node.SyntaxTree, annotated.SyntaxTree);
        StructuralHonestySyntaxRewriter rewriter = annotated.CreateRewriter(options, cancellationToken);
"@

    Edit-Source 'src/CodeAnalysis.CSharp/StaticPathClassification.cs' @'
        return staticPrefixes.Count == 0
'@ @"
        System.Threading.Interlocked.Add(ref $counters.StaticPrefixesAnnotated, staticPrefixes.Count);

        return staticPrefixes.Count == 0
"@

    $walker = 'src/CodeAnalysis.CSharp/StructuralHonestyIndentationWalker.cs'

    Edit-Source $walker @'
    private SyntaxNodeOrToken ReplaceInContext(SyntaxNodeOrToken oldContext, SyntaxNodeOrToken newPart, ContextMode mode)
    {
'@ @"
    private SyntaxNodeOrToken ReplaceInContext(SyntaxNodeOrToken oldContext, SyntaxNodeOrToken newPart, ContextMode mode)
    {
        $counters.Hit(ref $counters.ReplaceInContextCalls);

"@

    Edit-Source $walker @'
        while (true)
        {
            SyntaxNode parent = context.Parent!;
            int ordinal = GetChildOrdinal(parent, context);
'@ @"
        while (true)
        {
            $counters.Hit(ref $counters.ReplaceInContextAncestorSteps);
            SyntaxNode parent = context.Parent!;
            int ordinal = GetChildOrdinal(parent, context);
"@

    Edit-Source $walker @'
    private SyntaxNode WithLatestSiblings(SyntaxNode parent, int skip, ContextMode mode)
    {
'@ @"
    private SyntaxNode WithLatestSiblings(SyntaxNode parent, int skip, ContextMode mode)
    {
        $counters.Hit(ref $counters.WithLatestSiblingsCalls);

"@

    Edit-Source $walker @'
        return nodes is null && tokens is null
            ? parent
            : parent.ReplaceSyntax(
'@ @"
        if (nodes is not null || tokens is not null)
        {
            $counters.Hit(ref $counters.WithLatestSiblingsRebuilds);
        }

        return nodes is null && tokens is null
            ? parent
            : parent.ReplaceSyntax(
"@

    $rewriter = 'src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs'

    Edit-Source $rewriter @'
        // Inline spacing comes first, so the owner's layout sees its normalized gaps.
        (TSyntaxNode spaced, bool spacingChanged) = normalizeSpacing(node);

        if (spacingChanged)
        {
            ChangesApplied = true;
'@ @"
        $counters.Hit(ref $counters.VisitTwiceCalls);

        // Inline spacing comes first, so the owner's layout sees its normalized gaps.
        (TSyntaxNode spaced, bool spacingChanged) = normalizeSpacing(node);

        if (spacingChanged)
        {
            $counters.Hit(ref $counters.Pass1SpacingChanged);
            ChangesApplied = true;
"@

    Edit-Source $rewriter @'
        (TSyntaxNode newNode, bool changed) = format(spaced);

        if (changed)
        {
            ChangesApplied = true;
'@ @"
        (TSyntaxNode newNode, bool changed) = format(spaced);

        if (changed)
        {
            $counters.Hit(ref $counters.Pass1FormatChanged);
            ChangesApplied = true;
"@

    Edit-Source $rewriter @'
        (newNode, changed) = format(visited);

        ChangesApplied |= changed;
'@ @"
        $counters.Hit(ref $counters.Pass2Calls);
        (newNode, changed) = format(visited);

        if (changed)
        {
            $counters.Hit(ref $counters.Pass2Changed);
        }

        ChangesApplied |= changed;
"@

    # Text and line queries: record which tree each one hits and whether it builds the tree's text.
    Edit-Source 'src/CodeAnalysis.CSharp/Extensions/FormattingOptionsExtensions.cs' `
        'SourceText sourceText = syntaxTree.GetText(cancellationToken);' `
        "SourceText sourceText = $counters.Text(syntaxTree).GetText(cancellationToken);"

    $maxLine = 'src/CodeAnalysis.CSharp/Extensions/MaxLineLengthExtensions.cs'

    Edit-Source $maxLine `
        'TextLine line = node.SyntaxTree.GetText(cancellationToken).Lines.GetLineFromPosition(target.SpanStart);' `
        "TextLine line = $counters.Text(node.SyntaxTree).GetText(cancellationToken).Lines.GetLineFromPosition(target.SpanStart);"

    Edit-Source $maxLine `
        'TextLineCollection lines = node.SyntaxTree.GetText(cancellationToken).Lines;' `
        "TextLineCollection lines = $counters.Text(node.SyntaxTree).GetText(cancellationToken).Lines;"

    $trivia = 'src/CodeAnalysis.CSharp/Extensions/SyntaxTriviaExtensions.cs'

    Edit-Source $trivia `
        'SourceText sourceText = syntaxTree.GetText(cancellationToken);' `
        "SourceText sourceText = $counters.Text(syntaxTree).GetText(cancellationToken);"

    Edit-Source $trivia `
        'SourceText text = trivia.SyntaxTree!.GetText(cancellationToken);' `
        "SourceText text = $counters.Text(trivia.SyntaxTree!).GetText(cancellationToken);"

    Edit-Source $trivia `
        '&& syntaxTree.GetLineSpan(trivia.FullSpan, cancellationToken).EndLinePosition.Character == 0);' `
        "&& $counters.Text(syntaxTree).GetLineSpan(trivia.FullSpan, cancellationToken).EndLinePosition.Character == 0);"

    Edit-Source 'src/CodeAnalysis.CSharp/Extensions/IsLeadingExtensions.cs' `
        'FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(targetSpan, cancellationToken);' `
        "FileLinePositionSpan lineSpan = $counters.Text(syntaxTree).GetLineSpan(targetSpan, cancellationToken);"

    $multiline = 'src/CodeAnalysis.CSharp/Extensions/MultilineExtensions.cs'

    Edit-Source $multiline `
        'FileLinePositionSpan lineSpan = syntaxTree.GetLineSpan(span, cancellationToken);' `
        "FileLinePositionSpan lineSpan = $counters.Text(syntaxTree).GetLineSpan(span, cancellationToken);"

    Edit-Source $multiline `
        'FileLinePositionSpan targetLineSpan = syntaxTree.GetLineSpan(span, cancellationToken);' `
        "FileLinePositionSpan targetLineSpan = $counters.Text(syntaxTree).GetLineSpan(span, cancellationToken);"

    Edit-Source $multiline `
        'FileLinePositionSpan otherLineSpan = syntaxTree.GetLineSpan(otherSpan, cancellationToken);' `
        "FileLinePositionSpan otherLineSpan = $counters.Text(syntaxTree).GetLineSpan(otherSpan, cancellationToken);"

    Copy-Item (Join-Path $PSScriptRoot 'PerfCounters.cs.template') 'src/CodeAnalysis.CSharp/PerfCounters.cs'
    git add --intent-to-add src/CodeAnalysis.CSharp/PerfCounters.cs
    git diff "--output=$(Join-Path $PSScriptRoot '../counters.patch')" -- src
    Write-Host "Wrote tests/PerfBaseline/counters.patch ($((git diff --shortstat -- src) -join ''))"
}
finally {
    git reset --quiet -- src/CodeAnalysis.CSharp/PerfCounters.cs 2>$null
    Remove-Item -ErrorAction SilentlyContinue src/CodeAnalysis.CSharp/PerfCounters.cs
    git checkout -- src

    if (git status --porcelain -- src) {
        throw 'src/ is not clean after generating the patch.'
    }
}
