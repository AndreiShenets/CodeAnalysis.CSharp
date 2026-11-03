# Exclusions

Explicit exclusions from structural-honesty formatting.

## Excluded Constructs

### Using directives

Directive-owned keyword, direct-child-start and semicolon boundaries follow the approved [UsingDirective tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/UsingDirective/) under [#232](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/232), approved at `442e050` in [#334](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/334). This applies to ordinary, global, static, alias and applicable unsafe forms.

The formatter does not rewrite interiors of these delegated children:

- `Alias` (`NameEqualsSyntax`), including the alias name / equals boundary; its own work remains [#330](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/330).
- `NamespaceOrType`, including qualified names, alias-qualified names, generic names, type-argument lists and other alias-target type interiors.

Direct-child placement may change exterior trivia without shifting descendant lines. Independently supported descendants do not bypass these interior exclusions.

### Namespace declarations

The formatter does not rewrite qualified names in namespace declarations.

### Malformed or non-compiling code

The formatter does not analyze or fix constructs that depend on parser recovery, missing tokens, skipped tokens, or otherwise unfinished source.

## Not Excluded

The following remain in scope even when they look declaration-like:

- type base lists
- primary constructor parameter lists
- expression-bodied members
- `where` clauses
- attached argument, element, and initializer blocks

Declaration-prefix formatting belongs to each declaration's contract, including [methods](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/) and [constructor-owned layout tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/LayoutTests.cs). Missing contracts for other declaration kinds do not exclude their independently supported children; apply the [all-host default](foundation.md#all-host-default).
