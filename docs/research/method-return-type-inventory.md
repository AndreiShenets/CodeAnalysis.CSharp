# Direct method return-type inventory

Research for [issue #26](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/26). This is a factual syntax/ownership inventory, not a formatting contract. The inventory counts only the outer node stored in `MethodDeclarationSyntax.ReturnType`; it does not recursively promote descendants into additional map entries.

## Version and evidence

The repository at `999931d` pins `Microsoft.CodeAnalysis.CSharp` and its related Roslyn packages to **5.9.0** in [Directory.Packages.props](../../Directory.Packages.props). Source inspection and the compilation probe use that version. Repository [source authority](../specs/structural-honesty/index.md#sources-and-status) makes syntax specs binding and current tests evidence of behavior, not new requirements.

The package's [published NuGet manifest](https://api.nuget.org/v3-flatcontainer/microsoft.codeanalysis.csharp/5.9.0/microsoft.codeanalysis.csharp.nuspec) records Roslyn commit **`35d9211b841e7613c1d2f8f5af6d628ace696c4c`**. Every Roslyn source link below is pinned to that commit. Primary evidence is the complete `TypeSyntax` inheritance inventory in the [syntax schema][schema], checked against the member-return parser path rather than assuming every `TypeSyntax` subclass is valid in this slot.

## Property versus kind

`ReturnType` is a property whose declared type is `TypeSyntax`; it is not a `SyntaxKind`. A method is `SyntaxKind.MethodDeclaration`; its `ReturnType.Kind()` identifies the actual outer type node. A semantic return type or an alias target is a different inventory from this syntax-node inventory. The [pinned method schema][method-schema] defines the slot. [Microsoft's API reference](https://learn.microsoft.com/dotnet/api/microsoft.codeanalysis.csharp.syntax.methoddeclarationsyntax.returntype) also confirms the property signature; its currently indexed 5.3.0 source links are not the version pin for this research.

The method owns return-type start placement and moves the whole return-type child during its width fallback while preserving its interior. See [method ownership](../specs/structural-honesty/syntax/method-declaration.md#syntax-kind-and-owned-layout) and [width processing, step 6](../specs/structural-honesty/syntax/method-declaration.md#triggers-and-right-to-left-width-processing). The [shared direct-child boundary](../specs/structural-honesty/foundation.md#rewrite-ownership-and-contextual-observation) distinguishes a node's own tokens and child-start boundaries from delegated child interiors.

## Outer-kind inventory

Excluding the separately tracked `RefType`, ten kinds have ordinary method-return forms. Fragments below identify syntax shapes, not formatting examples. The boundary column describes tree structure available to an owning contract; it does not select line breaking, indentation, joining, or width behavior. All property/token relationships in the table come from the [pinned syntax schema, lines 13–426][schema].

| Actual `SyntaxKind` / syntax class | Representative return-type fragment | Direct structure and internal boundaries | Existing kind-specific binding spec / discussion disposition |
| --- | --- | --- | --- |
| `IdentifierName` / `IdentifierNameSyntax` | `C`, `T`, `dynamic`, `nint`, `nuint`, an alias name | One `Identifier` token; no internal code-part boundary. | No standalone spec. Atomic: only parent-owned exterior placement is exposed here. |
| `PredefinedType` / `PredefinedTypeSyntax` | `void`, `int`, `string` | One `Keyword` token; no internal code-part boundary. | No standalone spec. Atomic: only parent-owned exterior placement is exposed here. |
| `GenericName` / `GenericNameSyntax` | `List<int>` | Own `Identifier` token followed by direct `TypeArgumentList` child. Identifier/list attachment is a direct boundary; `<`, arguments, commas, and `>` belong inside the child. | No standalone spec. Candidate for separate full-contract discussion. |
| `QualifiedName` / `QualifiedNameSyntax` | `System.String`, `System.Collections.Generic.List<int>` | Direct `Left` (`NameSyntax`), own `DotToken`, direct `Right` (`SimpleNameSyntax`): left/dot and dot/right boundaries. Each name's interior is delegated. | No standalone spec. Candidate for separate full-contract discussion. |
| `AliasQualifiedName` / `AliasQualifiedNameSyntax` | `global::C`, `A::C` | Direct `Alias` (`IdentifierNameSyntax`), own `ColonColonToken`, direct `Name` (`SimpleNameSyntax`): alias/`::` and `::`/name boundaries. | No standalone spec. Candidate for separate full-contract discussion. |
| `ArrayType` / `ArrayTypeSyntax` | `int[]`, `int[,][]` | Direct `ElementType` and `RankSpecifiers` list entries: element/first-rank and inter-rank boundaries. Brackets, rank commas, and size placeholders are inside each `ArrayRankSpecifierSyntax`. | No standalone spec. Candidate for separate full-contract discussion. |
| `PointerType` / `PointerTypeSyntax` | `int*`, `void*`, `int**` | Direct `ElementType`, own `AsteriskToken`: element/`*` boundary. Repeated `*` wraps another pointer child. | No standalone spec. Candidate for separate full-contract discussion. |
| `NullableType` / `NullableTypeSyntax` | `int?`, `string?`, `int[]?` | Direct `ElementType`, own `QuestionToken`: element/`?` boundary. The same syntax kind represents nullable value types and nullable-reference annotations. | No standalone spec. Candidate for separate full-contract discussion. |
| `TupleType` / `TupleTypeSyntax` | `(int First, string Second)` | Own parentheses and comma separators; direct `Elements` list entries are `TupleElementSyntax`. Entry `Type` and optional `Identifier` belong to the element child, not directly to the tuple. | No standalone spec. Candidate for separate full-contract discussion. |
| `FunctionPointerType` / `FunctionPointerTypeSyntax` | `delegate*<int, void>`, `delegate* unmanaged[Cdecl]<int>` | Own `DelegateKeyword`, own `AsteriskToken`, optional direct `CallingConvention`, and direct `ParameterList`. Prefix-token and child-start boundaries are available; convention/list interiors are delegated. | No standalone spec. Candidate for separate full-contract discussion. |

“No standalone spec” reflects the inspected [syntax-spec directory and index](../specs/structural-honesty/index.md#syntax-specs). The method's existing exterior contract still applies. In particular, the [explicit-interface-specifier contract](../specs/structural-honesty/syntax/explicit-interface-specifier.md#syntax-kind-and-owned-layout) delegates its qualifying-name interior; it is not a `QualifiedName` or `AliasQualifiedName` contract. Likewise, the existing [type-parameter-list](../specs/structural-honesty/syntax/type-parameter-list.md) and [parameter-list](../specs/structural-honesty/syntax/parameter-list.md) contracts do not by their names cover type-argument lists or function-pointer parameter lists.

## Exhaustiveness and parser-context distinctions

### Why this is the complete outer-kind set

The [schema][schema] has thirteen concrete `TypeSyntax` descendants: the ten table entries plus `RefType`, `ScopedType`, and `OmittedTypeArgument`. `NameSyntax` and `SimpleNameSyntax` are abstract. Checking that inheritance closure is necessary but insufficient: the return parser establishes which of these can actually occupy a source-parsed method slot.

1. [Member parsing][member-parser] obtains the type with `ParseReturnType()` and passes it to `ParseMethodDeclaration()`. [Method construction][return-parser] places that same node in the return-type slot. `ParseReturnType()` invokes `ParseTypeOrVoid()`.
2. [`ParseTypeOrVoid()` / `ParseType()` / `ParseTypeCore()`][type-parser] handle standalone `void`, the outer `ref` wrapper, and successive `?`, `*`, and array-rank wrappers. The method path uses normal type parsing; restrictions for pattern/tuple-expression disambiguation in other parse modes are not method-return restrictions.
3. [`ParseUnderlyingType()`][underlying-parser] produces predefined types, names, tuple types, or function-pointer types. Failure produces a missing `IdentifierName`, not a new outer kind. [Simple-name parsing][simple-name-parser] and [qualified-name parsing][qualified-name-parser] supply the four name kinds.
4. Consequently the fresh-source method path has eleven possible outer kinds, including `RefType`. Removing that separately tracked kind leaves the ten-row inventory. This is a parser-kind result; compilation is still required to establish that a particular spelling/composition is a valid method return.

### `ScopedType`

`ScopedTypeSyntax` is a real `TypeSyntax` subclass with an own `ScopedKeyword` token and direct `Type` child, but it is **not produced as a direct method return by this fresh-source parser path**. [Declaration-modifier parsing][modifier-parser] may recognize `scoped` as a modifier; [method construction][return-parser] keeps modifiers separate from `ReturnType`. The [field path][field-scoped-parser] explicitly transfers a scoped modifier into a `ScopedType` wrapper, and [local declaration parsing][local-scoped-parser] explicitly wraps a local-variable type after returning early for a local function. Those contextual operations are absent from the method-return path. A type identifier spelled `scoped` is instead an ordinary name. Neither an invalid scoped method modifier nor a scoped local justifies adding `ScopedType` to this direct-method map.

### `OmittedTypeArgument`

`OmittedTypeArgumentSyntax` has one `OmittedTypeArgumentToken` and is a placeholder for an unbound generic argument. Its [parser creation site][omitted-parser] is inside `ParseTypeArgumentList()`: `G<>` or `G<,>` has an outer `GenericName`, with omitted-argument descendants. That path can also occur in semantically invalid return syntax; it does not produce an outer omitted return node. A missing type recovered as `IdentifierName` is a different case. Array-rank omitted sizes are another distinct kind, `OmittedArraySizeExpression`, inside the rank child rather than a type argument or direct return. Sources: [schema][schema], [underlying-type recovery][underlying-parser], and [array-rank parsing][rank-parser].

### Ref wrappers and function-pointer descendants

`ref T` and `ref readonly T` both have outer `RefType`. Its direct parts are `RefKeyword`, optional `ReadOnlyKeyword`, and `Type`; the [ref parser][type-parser] parses that child in `AfterRef` mode. Thus `ref int[]` has outer `RefType`, not `ArrayType`. The existing [ref-type contract](../specs/structural-honesty/syntax/ref-type.md#syntax-kind-and-owned-layout) governs those direct internal boundaries and explicitly distinguishes function-pointer modifiers.

`delegate*<int, void>` has outer `FunctionPointerType`, not `PointerType`. An additional pointer suffix would be a separate wrapper. Its [schema][schema] puts calling-convention and parameter-list nodes directly under the function pointer. Both input entries and the final return entry are `FunctionPointerParameterSyntax`, with their own [modifier list and type child][fp-parameter-schema]. [Entry parsing][fp-entry-parser] consumes parameter modifiers before parsing each type: in `delegate*<ref int, ref readonly int>`, the `ref` / `readonly` tokens are entry modifiers, not `RefType` wrappers. A nested function pointer is the entry's type descendant. Calling-convention nodes, convention-list entries, parameter lists, and parameter entries are not `TypeSyntax` and never become extra direct-method return kinds merely by appearing below this node.

### Contextual names, aliases, and wrapping

- `dynamic`, `var`, `nint`, and `nuint` use `IdentifierName` syntax, not distinct type-node kinds or `PredefinedType`. The predefined-token list is explicit in the [schema][schema], while [internal `TypeSyntax` helpers][type-helpers] identify `var`, `nint`, and `nuint` by identifier spelling. Name parsing preserves their name-node representation. `var` does not introduce inferred method returns: a compiling return spelled `var` must resolve as a real named type/alias; an unresolved contextual `var` return remains invalid. See also the official [contextual-keyword explanation](https://learn.microsoft.com/dotnet/csharp/language-reference/language-specification/lexical-structure#644-keywords) and [CS0825](https://learn.microsoft.com/dotnet/csharp/misc/cs0825).
- A using-alias reference such as `R` is `IdentifierName` even when its target is a tuple, array, pointer, or other composite type. Syntax classification follows the written name, not semantic alias expansion. `global::C` or a suitable namespace/extern alias form `A::C` is `AliasQualifiedName`; `global::N.C` is outer `QualifiedName` with an alias-qualified left descendant. See [name parsing][qualified-name-parser] and [name schema][schema].
- Count the outer wrapper: `G<int>[]` is `ArrayType`, `int[]?` is `NullableType`, `int?[]` is `ArrayType`, and `ref int?[]` is `RefType`. Consecutive array ranks belong to one array node's rank list, whereas repeated pointer suffixes nest pointer nodes. The [suffix parser][type-parser] and [schema][schema] determine those shapes; no recursive closure of their children is added to the map.

### Malformed and synthetic trees

Keep three evidence sets separate: compiling source, fresh parser output, and factory-built trees. Parser acceptance alone does not prove valid code: missing names, unbound generic returns, invalid wrappers, or malformed function pointers may still produce familiar kinds. [Underlying-type recovery][underlying-parser] creates a missing identifier; [function-pointer recovery][fp-recovery-parser] can retain a function-pointer node with missing delimiters/types.

The [public generated method factory][method-factory] accepts a non-null `TypeSyntax` without a return-kind restriction. A factory-built method can therefore store `ScopedType` or `OmittedTypeArgument` directly, even though the fresh-source method parser does not produce them there. These API-constructible shapes do not establish compiling-source formatting requirements. The repository's [safety boundary](../specs/structural-honesty/foundation.md#safety-boundaries) remains unchanged.

## Repository evidence, not new requirements

- [Method header tests](../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/MethodDeclaration/Header/Tests.cs): `Fix_preserves_generic_return_type_interior` actually uses an outer **`QualifiedName`**, with a nested generic name; `Fix_preserves_tuple_return_type_interior` uses an outer tuple. Both preserve delegated interior layout while changing method-owned boundaries. Test names alone are not a kind inventory.
- [Method indentation tests](../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyIndentationWalkerTests/MethodDeclaration/Header/Tests.cs): `GetIndentCount_for_return_type_parts_sharing_first_token` explicitly casts `ReturnType` to `QualifiedNameSyntax`; nearby tests cover predefined, qualified-generic, tuple, ref, and ref-readonly returns. These query tests are not proof of exhaustive compiling-source coverage.
- [Ref-type ownership tests](../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/RefType/OwnershipTests.cs) contain delegated generic, qualified, tuple, array, and nullable interiors, mostly in delegate declarations. They establish evidence for preserving those interiors, not direct method-return occurrences or child formatting rules.
- [Ref-type host tests](../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/RefType/HostTests.cs) distinguish scoped locals and function-pointer ref modifiers. `No_diagnostic_for_function_pointer_ref_modifiers` uses a field, not a method return.
- [Safety tests](../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/SafetyTests.cs) cover unfinished documents. The binding [safety boundary](../specs/structural-honesty/foundation.md#safety-boundaries) requires finished, compiling source and excludes malformed syntax/parser-recovery artifacts.

## Discussion candidates and scope

The eight composite kinds in the table each expose structural boundaries and lack a binding kind-specific contract: **`GenericName`, `QualifiedName`, `AliasQualifiedName`, `ArrayType`, `PointerType`, `NullableType`, `TupleType`, and `FunctionPointerType`**. They are candidates for separate full-contract grilling, not merely isolated width questions. Decisions still needed include accepted layouts, boundary ownership, triggers, indentation baselines, trivia handling, width/parent cooperation, and coverage, inheriting already-binding shared rules rather than reopening them. This note chooses none of those outcomes. The [all-host default](../specs/structural-honesty/foundation.md#all-host-default) remains relevant when those contracts are discussed.

Atomic identifiers and predefined types have no internal multi-part layout to settle in this inventory. Descendant lists, ranks, tuple elements, calling conventions, and nested type nodes remain delegated interiors; their existence does not make them direct method children or automatically add them to this map. Record a dependency only where a discussion identifies an actual prerequisite. In particular, [type-argument-list discussion #50](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/50) is separate from the generic-name boundary and remains outside this map. `RefType` already has its [all-host binding contract](../specs/structural-honesty/syntax/ref-type.md).

## Reproducible compilation probe

Assets: [source](assets/method-return-types/Program.cs), [project](assets/method-return-types/ReturnTypes.csproj), and [captured results](assets/method-return-types/results.txt). Run from the repository root after restoring the existing solution packages:

```powershell
dotnet run --project docs/research/assets/method-return-types/ReturnTypes.csproj
```

The standalone research project directly references the already-restored Roslyn **5.9.0** assemblies; it adds no package dependency and is not included in the solution. It locates the cache through `NUGET_PACKAGES` or the user-profile default; override a custom location with `-p:RoslynPackageRoot=<package-cache>`. The probe uses .NET 10 trusted-platform assemblies as compilation metadata references, `LanguageVersion.Latest` (reported as **CSharp14**), regular source, DLL output, `allowUnsafe: true`, and `#nullable enable` in the positive fixture. The run on 2026-10-12 used SDK **10.0.401** and reported Roslyn informational version `5.9.0-1.26357.3+35d9211b841e7613c1d2f8f5af6d628ace696c4c`.

- **30 method declarations emitted successfully, with zero compilation errors.** Each return node was verified to have its method as its direct parent; the observed kind set matched the ten inventory kinds plus `RefType`. The captured output lists each method's outer kind and direct child/token kinds.
- Positive controls include `void`, nullable value/reference types, default/managed/unmanaged function pointers, contextual names, aliases to primitive/tuple/pointer types, generic and qualified aliases, multiple array ranks, nullable tuples, arrays of nullable/function-pointer types, and ref/ref-readonly returns. These are compiling syntax witnesses, not formatter fixtures or agreed layouts.
- **Seven negative contexts were rejected.** Both `scoped ref int` and `scoped int` method returns parse without syntax errors, with `scoped` outside the return node, but fail compilation with `CS0106`. Unresolved return `var` and return `G<>` also parse without syntax errors but fail binding (`CS0825` / `CS7003`). Singleton tuples, `void?`, and unfinished parameter lists demonstrate parser recovery. This is why syntax diagnostics alone cannot establish valid formatting input.
- Factory-only controls successfully store `ScopedType` and `OmittedTypeArgument` in a synthetic method slot; they are not compiling-source witnesses. Reflection independently reports the same thirteen concrete `TypeSyntax` classes as the schema inspection.
- The final fresh run passed all probe checks and matched the captured results line for line. This validates the factual inventory, not formatter behavior or implementation coverage.

[schema]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Syntax/Syntax.xml#L13-L426
[method-schema]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Syntax/Syntax.xml#L3952-L3989
[member-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L3327-L3398
[return-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L3740-L3761
[type-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L7605-L7744
[underlying-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L8033-L8065
[simple-name-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L6241-L6277
[qualified-name-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L7087-L7152
[modifier-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L1363-L1387
[field-scoped-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L5242-L5261
[local-scoped-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L10573-L10616
[omitted-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L6603-L6625
[rank-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L7924-L7982
[fp-parameter-schema]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Syntax/Syntax.xml#L4445-L4461
[fp-entry-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L8096-L8132
[fp-recovery-parser]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Parser/LanguageParser.cs#L8076-L8093
[type-helpers]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Syntax/InternalSyntax/TypeSyntax.cs#L9-L19
[method-factory]: https://github.com/dotnet/roslyn/blob/35d9211b841e7613c1d2f8f5af6d628ace696c4c/src/Compilers/CSharp/Portable/Generated/CSharpSyntaxGenerator/CSharpSyntaxGenerator.SourceGenerator/Syntax.xml.Main.Generated.cs#L5490-L5502
