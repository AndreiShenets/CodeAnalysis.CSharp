# C# Formatting Specification

Specification for Roslyn Code Analyzer and Formatter based on the
[Code Style Holy Wars](https://github.com/AndreiShenets/code-style-holy-wars) principles.

---

## Guiding Principles

All rules derive from three priorities applied in strict order:

1. **Readability** — reduce reading effort first
2. **Writability** — reduce writing effort without contradicting readability
3. **Visual Style** — code must look consistent and not irritate; must not contradict priorities 1 or 2

These priorities are implemented by triggering the brain's *Visual Thinking* mechanism:

| Mechanism       | Implementation in code                                 |
|-----------------|--------------------------------------------------------|
| Size            | SCREAMING_SNAKE_CASE for constants to signal importance |
| Proximity       | Blank lines to group related statements into blocks    |
| Alignment       | Vertical alignment only, via new lines and indentation |
| Eliminate noise | Short, context-aware names; no redundant text          |

> **Horizontal alignment is forbidden.** It creates fragile code: any rename that changes the
> longest token forces reformatting of every aligned line.

---

## Rule Index

| ID           | Title                                        | Severity |
|--------------|----------------------------------------------|----------|
| CS-FMT-001   | Line length limit                            | Warning  |
| CS-FMT-002   | Indentation unit                             | Error    |
| CS-FMT-003   | Required braces for block statements         | Error    |
| CS-FMT-004   | Opening brace placement                      | Error    |
| CS-FMT-005   | Blank lines between logical blocks           | Warning  |
| CS-FMT-006   | No blank line after opening brace            | Warning  |
| CS-FMT-007   | No blank line before closing brace           | Warning  |
| CS-FMT-008   | Method/constructor declaration — long form   | Error    |
| CS-FMT-009   | Method/constructor call — long form          | Error    |
| CS-FMT-010   | Method chaining alignment                   | Error    |
| CS-FMT-011   | Conditional expression alignment             | Error    |
| CS-FMT-012   | Boolean operator placement                   | Error    |
| CS-FMT-013   | String concatenation alignment               | Error    |
| CS-FMT-014   | Expression-bodied member layout              | Error    |
| CS-FMT-015   | Lambda expression layout                     | Error    |
| CS-FMT-016   | Object and collection initializer layout     | Warning  |
| CS-FMT-017   | Constant naming — SCREAMING_SNAKE_CASE       | Error    |
| CS-FMT-018   | No trailing whitespace                       | Error    |
| CS-FMT-019   | Single blank line between type members       | Warning  |
| CS-FMT-020   | Two blank lines between top-level types      | Warning  |

---

## Rules

### CS-FMT-001 — Line length limit

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** Every line in every C# source file

Lines must not exceed **120 characters**.

Long lines hide important content off-screen, force horizontal scrolling, and prevent two-panel
side-by-side editing. When a line exceeds the limit, apply the applicable layout rule for that
construct (CS-FMT-008, CS-FMT-009, CS-FMT-010, CS-FMT-011, etc.).

---

### CS-FMT-002 — Indentation unit

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Every indented line

Each indentation level must use **4 spaces**. Tabs are not permitted.

4 spaces are narrow enough to avoid excessive nesting width and wide enough to be clearly
distinguishable from 2-space indentation.

```csharp
// Correct
public void Method()
{
    if (condition)
    {
        DoSomething();
    }
}

// Incorrect — tabs
public void Method()
{
	if (condition)
	{
		DoSomething();
	}
}

// Incorrect — 2 spaces
public void Method()
{
  if (condition)
  {
    DoSomething();
  }
}
```

---

### CS-FMT-003 — Required braces for block statements

**Severity:** Error  
**Category:** Formatting / Safety  
**Applies to:** `if`, `else`, `for`, `foreach`, `while`, `do`, `using`, `lock`, `fixed`

All block statements **must** use explicit braces even when the body is a single statement.
Omitting braces is fragile: adding a second statement to the body silently changes program
behaviour if the developer forgets to add braces.

```csharp
// Correct
if (condition)
{
    DoSomething();
}

// Incorrect
if (condition)
    DoSomething();
```

Single-expression `if` used as an early-return guard is still subject to this rule:

```csharp
// Correct
if (!condition)
{
    return;
}

// Incorrect
if (!condition) return;
```

---

### CS-FMT-004 — Opening brace placement (Allman style)

**Severity:** Error  
**Category:** Formatting  
**Applies to:** All brace-delimited blocks — types, methods, properties, indexers, `if`, loops,
`switch`, `try/catch/finally`, object initializers when in multi-line form

The opening brace must be on its **own line** at the same indentation level as its owning
statement. This creates consistent vertical alignment of block boundaries.

```csharp
// Correct
public class MyClass
{
    public void Method()
    {
        if (condition)
        {
            DoSomething();
        }
    }
}

// Incorrect — K&R style
public class MyClass {
    public void Method() {
        if (condition) {
            DoSomething();
        }
    }
}
```

**Exception:** Object / collection initializers whose entire content fits on a **single line** may
keep the opening brace on the same line (see CS-FMT-016).

---

### CS-FMT-005 — Blank lines between logical blocks

**Severity:** Warning  
**Category:** Readability  
**Applies to:** Method bodies, constructor bodies, property accessors

Related statements must be grouped into visual blocks separated by **exactly one** blank line.

Typical block boundaries:
- Between the variable-initialisation group and subsequent processing
- Between each distinct processing step
- Before the `return` statement when there is preceding logic

```csharp
// Correct
public ResultType Process(FirstType first, SecondType second)
{
    LocalType local = Compute(first, second);

    local = Transform(local);
    local = Validate(local);

    if (local.IsReady)
    {
        Commit(local);
    }

    return local.Result;
}

// Incorrect — no blank lines; all statements merged into one block
public ResultType Process(FirstType first, SecondType second)
{
    LocalType local = Compute(first, second);
    local = Transform(local);
    local = Validate(local);
    if (local.IsReady)
    {
        Commit(local);
    }
    return local.Result;
}
```

**Multiple blank lines** (two or more) between statements inside a body are never allowed.

---

### CS-FMT-006 — No blank line after opening brace

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** All block openings (types, methods, property accessors, control flow bodies)

No blank line may appear **immediately after** an opening brace.

```csharp
// Correct
public void Method()
{
    DoSomething();
}

// Incorrect
public void Method()
{

    DoSomething();
}
```

---

### CS-FMT-007 — No blank line before closing brace

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** All block closings

No blank line may appear **immediately before** a closing brace.

```csharp
// Correct
public void Method()
{
    DoSomething();
}

// Incorrect
public void Method()
{
    DoSomething();

}
```

---

### CS-FMT-008 — Method/constructor declaration — long form

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Method declarations, constructor declarations, indexer declarations, delegate
declarations with parameters

When a declaration including its modifiers, return type, name, and parameter list fits within 120
characters **on a single line**, keep it on one line.

When it does **not** fit, use the following layout:

1. Keep modifiers, return type, and method name on the first line followed by `(`.
2. Each parameter on its **own line**, indented **one level** from the method header.
3. The closing `)` on its **own line** at the same indentation as the method header.
4. `{` or `=>` on the line after `)` following rule CS-FMT-004 or CS-FMT-014.

```csharp
// Short — fits on one line
public ResultType Method(FirstType first, SecondType second)
{
}

// Long — does not fit
public ResultType ArbitraryMethodName(
    FirstArgumentType firstArgument,
    SecondArgumentType secondArgument,
    ThirdArgumentType thirdArgument
)
{
}

// Expression-bodied long form
public ResultType ArbitraryMethodName(
    FirstArgumentType firstArgument,
    SecondArgumentType secondArgument,
    ThirdArgumentType thirdArgument
) =>
    ComputeResult(firstArgument, secondArgument, thirdArgument);

// Incorrect — trailing closing paren
public ResultType ArbitraryMethodName(FirstArgumentType firstArgument,
                                      SecondArgumentType secondArgument)
{
}

// Incorrect — horizontal alignment of parameters
public ResultType ArbitraryMethodName(
    FirstArgumentType  firstArgument,
    SecondArgumentType secondArgument,
    ThirdArgumentType  thirdArgument
)
{
}
```

---

### CS-FMT-009 — Method/constructor call — long form

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Method invocations, constructor invocations (`new`), attribute arguments, base/this
constructor calls

When all arguments fit within 120 characters on a single line, keep them on one line.

When they do **not** fit:

1. Opening `(` stays on the line of the method name.
2. Each argument on its **own line**, indented **one level** from the call site.
3. The closing `)` on its **own line** at the same indentation as the call site.
4. When the call is the right-hand side of an assignment too long for one line, `=` stays on the
   first line and the call starts on the next line indented one level.

```csharp
// Short
var result = Method(first, second);

// Long — arguments do not fit
var result = LongMethodName(
    firstArgument,
    secondArgument,
    thirdArgument
);

// Assignment too long
LocalVariableType localVariable =
    Method(
        firstArgument,
        secondArgument
    );

// Nested construction
ImageFilteringDrawerPool<ArtistViewModel> pool =
    new ImageFilteringDrawerPool<ArtistViewModel>(
        imageDrawerOptions,
        new AllPassFilter<ArtistViewModel>(),
        new ExactYShift(
            TrackDrawingHelper.GROUP_INFO_MARGIN,
            new ExactXShift(TrackDrawingHelper.GROUP_INFO_MARGIN)
        )
    );

// Incorrect — arguments on the same line as the method name without fitting check
var result = LongMethodName(firstArgument,
                            secondArgument,
                            thirdArgument);
```

---

### CS-FMT-010 — Method chaining alignment

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Chains of member access and invocation expressions (LINQ and others)

When a method chain is broken across lines:

1. The chain target (receiver) is on the first line or on its own line.
2. Each chained call starts on its **own line** with the **`.` at the beginning** of that line.
3. All chained calls are indented **one level** from the chain target.

Placing the `.` at the beginning of the line immediately communicates what operation is being
performed; the reader may skip the rest if the operation is not relevant.

```csharp
// Correct — short enough to stay on one line
var result = items.OrderBy(x => x.Name).ToList();

// Correct — multi-line chain
return viewModels
    .OrderBy(item => item.LoweredAlbumArtist)
    .ThenBy(item => item.AlbumNameForSorting)
    .ThenBy(item => item.Year)
    .ThenBy(item => item.DiskNumber)
    .ThenBy(item => item.TrackNumber)
    .ThenBy(item => item.Title);

// Correct — chain within assignment
Dictionary<string, ILibrary> libraries =
    state
        .Libraries
        .Where(pair => pair.Value != null)
        .Select(pair => pair.Value)
        .ToDictionary(item => item.Name, item => item);

// Incorrect — dot at the end of line
return viewModels.
    OrderBy(item => item.LoweredAlbumArtist).
    ThenBy(item => item.Year);

// Incorrect — mixed inline and multi-line without consistent indentation
return viewModels.OrderBy(item => item.LoweredAlbumArtist)
    .ThenBy(item => item.Year);
```

---

### CS-FMT-011 — Conditional expression alignment in `if` / `while`

**Severity:** Error  
**Category:** Formatting  
**Applies to:** `if`, `else if`, `while`, `do-while` conditions

When the full condition fits on the `if (...)` line within 120 characters, keep it that way.

When it does **not** fit:

1. `if (` stays on its own line; the `(` is **not** moved.
2. Each condition clause on its **own line**, indented **one level** from `if`.
3. Boolean operators (`&&`, `||`) at the **beginning** of the clause line.
4. Grouped sub-conditions wrapped in their own `(...)` with the inner conditions following the
   same pattern.
5. The closing `)` on its **own line** at the same indentation as `if`.
6. `{` on the line after `)`.

```csharp
// Correct — fits on one line
if (localVariable.IsSomething(thirdArgument, SOME_CONSTANT))
{
}

// Correct — too long, broken form
if (
    range.TryGetValue("Group", out groupName)
    && range.TryGetValue("RIC", out ric)
    && (
        range.TryGetValue("ProcessedAt", out processedAtStr)
        || range.TryGetValue("Start", out startStr)
    )
    && TimeSpan.TryParse(startStr, out start)
)
{
}

// Incorrect — operator at the end of line
if (
    range.TryGetValue("Group", out groupName) &&
    range.TryGetValue("RIC", out ric)
)
{
}

// Incorrect — closing paren on same line as last condition
if (
    range.TryGetValue("Group", out groupName)
    && range.TryGetValue("RIC", out ric))
{
}
```

---

### CS-FMT-012 — Boolean operator placement in multi-line expressions

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Any multi-line boolean expression outside of `if`/`while` headers (e.g.,
assignments, return statements, variable initialisers)

Boolean operators (`&&`, `||`) must appear at the **beginning** of the continuation line, not at
the end of the preceding line.

```csharp
// Correct
bool enabled =
    localVariable.IsSomethingA(first, CONSTANT_A)
    && localVariable.IsSomethingB(second, CONSTANT_B)
    && localVariable.IsSomethingC(third);

// Incorrect — operators at end of line
bool enabled =
    localVariable.IsSomethingA(first, CONSTANT_A) &&
    localVariable.IsSomethingB(second, CONSTANT_B) &&
    localVariable.IsSomethingC(third);
```

---

### CS-FMT-013 — String concatenation alignment

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Multi-line string concatenation with `+`

When a string concatenation expression is broken across multiple lines:

1. The `+` operator is at the **beginning** of each continuation line.
2. All continuation lines are indented at the same level.
3. The closing `;` (or `,` if inside a call) is on the last expression line at the level of
   the `+` operators, or optionally on its own line at the original indentation level.

```csharp
// Correct — inline (short enough)
var s = $"{ArtistName};{AlbumName};{Title}";

// Correct — multi-line
public override string ToString() =>
    $"{ArtistName};"
    + $"{AlbumName};"
    + $"{Title};"
    + $"{Year};"
    + $"{DiskNumber};"
    + $"{TrackNumber};"
    ;

// Incorrect — operator at end of line
public override string ToString() =>
    $"{ArtistName};" +
    $"{AlbumName};" +
    $"{Title};";
```

---

### CS-FMT-014 — Expression-bodied member layout

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Expression-bodied methods, properties, operators, indexers

When using `=>` (expression body):

1. `=>` stays at the **end** of the declaration header line.
2. The body expression starts on the **next line**, indented **one level** from the declaration.

```csharp
// Correct — single expression fits on body line
public int Count => _items.Count;

// Correct — declaration fits on one line
public IEnumerable<T> Sort(IEnumerable<T> items) =>
    items.OrderBy(x => x.Name);

// Correct — long declaration, multi-line body
public IEnumerable<TrackViewModel> Sort(
    IEnumerable<TrackViewModel> viewModels,
    SortOptions options
) =>
    viewModels
        .OrderBy(item => item.LoweredAlbumArtist)
        .ThenBy(item => item.Year);

// Incorrect — => on its own line
public IEnumerable<T> Sort(IEnumerable<T> items)
    => items.OrderBy(x => x.Name);

// Incorrect — body on same line as declaration
public IEnumerable<T> Sort(IEnumerable<T> items) => items.OrderBy(x => x.Name).ThenBy(x => x.Id);
// (only if it exceeds 120 chars)
```

---

### CS-FMT-015 — Lambda expression layout

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Lambda expressions used as arguments or in assignments

A lambda's parameter list and its body form a **single logical block**. Layout rules:

**Inline lambda** — fits within the 120-character limit on one line:

```csharp
items.Where(x => x.IsActive)
```

**Statement-body lambda** — brace on a new line; body indented one level:

```csharp
items.Where(
    libraryPair =>
    {
        ILibrary existing = _libraries.GetValueOrDefault(libraryPair.Key);

        return existing == null
            || !ReferenceEquals(libraryPair.Value, existing);
    }
)
```

**Lambda as a named argument** — parameter(s) on the same line as `=>` (or on the next line when
very long); body follows:

```csharp
.ToDictionary(
    item =>
    {
        string key = item.Name;

        return key;
    },
    item => item,
    StringComparer.Ordinal
)
```

Rules:

1. `=>` stays at the **end** of the parameter line.
2. When the lambda body is a block, `{` is on the line after `=>` at the same indentation as the
   parameter list.
3. When the lambda body is an expression that fits on one line, it stays on the same line as `=>`.
4. When the lambda body expression is too long, it starts on the next line indented one level.

```csharp
// Incorrect — brace on same line as =>
items.Where(x => {
    return x.IsActive;
})
```

---

### CS-FMT-016 — Object and collection initializer layout

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** Object initializers and collection initializers

When the entire initializer fits on a single line within 120 characters:

```csharp
var point = new Point { X = 1, Y = 2 };
var list = new List<int> { 1, 2, 3 };
```

When it does **not** fit:

1. `{` on its own line at the same indentation as `new` (Allman, CS-FMT-004).
2. Each property/element on its **own line**, indented one level.
3. A **trailing comma** after the last element is allowed and recommended.
4. `}` on its own line at the same indentation as `{`.

```csharp
// Correct
var config = new ProcessOptions
{
    MaxRetries = 3,
    Timeout = TimeSpan.FromSeconds(30),
    EnableLogging = true,
};

// Incorrect — all on one line when exceeds 120 characters
var config = new ProcessOptions { MaxRetries = 3, Timeout = TimeSpan.FromSeconds(30), EnableLogging = true, ExtraLongProperty = "value" };
```

---

### CS-FMT-017 — Constant naming: SCREAMING_SNAKE_CASE

**Severity:** Error  
**Category:** Naming  
**Applies to:** `const` fields, `const` local variables, `static readonly` fields used as
physical/semantic constants

Constants must use **SCREAMING_SNAKE_CASE** (all uppercase, words separated by underscores).
This makes constants visually distinct and triggers *Size-based* Visual Thinking, signalling to
the reader that the value is a named invariant.

```csharp
// Correct
public const string SOME_SHOUTY_CONSTANT = "value";
private const int MAX_RETRY_COUNT = 3;
private static readonly TimeSpan DEFAULT_TIMEOUT = TimeSpan.FromSeconds(30);

// Incorrect
public const string SomeShoutedConstant = "value";
public const string someShoutedConstant = "value";
private const int maxRetryCount = 3;
```

**Note:** `static readonly` fields that represent mutable objects (e.g., `new List<T>()`) and are
not intended as semantic constants are exempt; they follow standard `PascalCase` field naming.

---

### CS-FMT-018 — No trailing whitespace

**Severity:** Error  
**Category:** Formatting  
**Applies to:** Every line in every C# source file

Lines must not contain trailing whitespace characters (spaces or tabs) after the last
non-whitespace character.  
Blank separator lines must be fully empty (zero characters before the newline).

---

### CS-FMT-019 — Single blank line between type members

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** Members within a class, struct, interface, or record

There must be **exactly one** blank line between consecutive member declarations (fields,
properties, constructors, methods, etc.).

```csharp
// Correct
public class MyClass
{
    private int _count;

    public int Count => _count;

    public void Increment()
    {
        _count++;
    }

    public void Reset()
    {
        _count = 0;
    }
}

// Incorrect — no blank lines between members
public class MyClass
{
    private int _count;
    public int Count => _count;
    public void Increment()
    {
        _count++;
    }
}

// Incorrect — two blank lines between members
public class MyClass
{
    private int _count;


    public int Count => _count;
}
```

**Exception:** A group of consecutive field declarations with no methods between them may be kept
contiguous (no blank lines) if they represent a cohesive data structure.

---

### CS-FMT-020 — Two blank lines between top-level type declarations

**Severity:** Warning  
**Category:** Formatting  
**Applies to:** Top-level type declarations in a file (`class`, `struct`, `interface`, `enum`,
`record`, `delegate`) that are not nested

Exactly **two** blank lines must separate top-level type declarations in the same file.

```csharp
// Correct
public class First
{
}


public class Second
{
}

// Incorrect — only one blank line
public class First
{
}

public class Second
{
}
```

---

## Summary of Layout Patterns

The table below cross-references the constructs most commonly encountered and the rules that
govern them.

| Construct                     | Rule(s)                          |
|-------------------------------|----------------------------------|
| Method/constructor declaration | CS-FMT-008                      |
| Method/constructor call        | CS-FMT-009                      |
| LINQ / method chain            | CS-FMT-010                      |
| `if` / `while` condition       | CS-FMT-011                      |
| Boolean expression             | CS-FMT-012                      |
| String concatenation           | CS-FMT-013                      |
| Expression-bodied member       | CS-FMT-014                      |
| Lambda                         | CS-FMT-015                      |
| Object/collection initializer  | CS-FMT-016                      |
| `const` / `static readonly`   | CS-FMT-017                      |
| All multi-line constructs      | CS-FMT-001, CS-FMT-002           |
| All braced blocks              | CS-FMT-003, CS-FMT-004           |
| Spacing / blank lines          | CS-FMT-005–CS-FMT-007, CS-FMT-018–CS-FMT-020 |

---

## Analyzer and Formatter Implementation Notes

### Diagnostic IDs

Use the prefix `CSHF` (C# Holy-wars Formatting) for all diagnostic descriptors, e.g.:

```
CSHF001  CS-FMT-001  Line length limit
CSHF002  CS-FMT-002  Indentation unit
...
CSHF020  CS-FMT-020  Two blank lines between top-level types
```

### Code Fix Providers

Each `DiagnosticAnalyzer` should be paired with a `CodeFixProvider` that automatically reformats
the offending node according to the rule. Fixes that cannot be applied safely without user review
must be classified as `FixAllProvider` with scope `Document` or `Solution`.

### Formatter Integration

Rules that affect whitespace only (CS-FMT-002, CS-FMT-004, CS-FMT-005–CS-FMT-007,
CS-FMT-018–CS-FMT-020) should additionally be expressed as a Roslyn `ISyntaxFormattingService`
or via `.editorconfig` where the standard .NET formatter already supports them, to avoid
duplicate logic.

### Interaction with `.editorconfig`

The following standard `.editorconfig` / `dotnet_diagnostic` settings align with this
specification and should be pre-configured in the repo:

```ini
[*.cs]
indent_style = space
indent_size = 4
max_line_length = 120
insert_final_newline = true
trim_trailing_whitespace = true

csharp_new_line_before_open_brace = all
csharp_new_line_before_else = true
csharp_new_line_before_catch = true
csharp_new_line_before_finally = true
csharp_new_line_before_members_in_object_initializers = true
csharp_new_line_before_members_in_anonymous_types = true
csharp_prefer_braces = true:error
```

Rules **not** covered by the standard formatter (CS-FMT-008 through CS-FMT-016) require custom
Roslyn analyzer + code fix implementations.

---

*Last updated: 2026-03-01*
