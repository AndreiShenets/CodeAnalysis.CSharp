# Indentation Matrix

The document shows indentation inserting and calculation logic, expected indentation counting result and if indentation insert expected.

## Triggers

- Line length > FormattingOptions.MaxLineLength
- SyntaxNode is multilined according to the [spec.md](./specs/structural-honesty-indentation-counting/spec.md)
- Special syntax family cases according to the [spec.md](./specs/structural-honesty-indentation-counting/spec.md)
- Comments type and placement

## Notes

- In this document `↓` indicates the position of the indentation and/or new line insert, if expected. If no `↓` is present, no change is expected.
- `Full Canonical Form` is a form after apply StructuralHonestySyntaxRewriter rewriter. Full canonical form is show for indent_size=4, indent_style=space settings

## Left Middle Right Family 

SyntaxKinds: `EqualsValueClause`, `SimpleAssignmentExpression`, `AddAssignmentExpression`, `SubtractAssignmentExpression`, `MultiplyAssignmentExpression`, `DivideAssignmentExpression`, `ModuloAssignmentExpression`, `AndAssignmentExpression`, `ExclusiveOrAssignmentExpression`, `OrAssignmentExpression`, `LeftShiftAssignmentExpression`, `RightShiftAssignmentExpression`, `CoalesceAssignmentExpression`, `UnsignedRightShiftAssignmentExpression`

Syntax classes: `EqualsValueClauseSyntax`, `AssignmentExpressionSyntax`

Indentation parent: Middle SyntaxToken like `=`, `*=`, `/=`, `%=`, `&=`, `|=`, `^=`, `<<=`, `>>=`, `??=`, `>>>=`, `=>`

### Right SyntaxNode.IsMultiline=false | MaxLineLengthExceeded=false

Input

```csharp
var value = other;
```

Result
- Canonical=true
- ExpectedIndentCount=0
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value = other;
```

### Right SyntaxNode.IsMultiline=false | MaxLineLengthExceeded=true

Input

```csharp
var value = ↓other;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value = 
    other;
```

### Right SyntaxNode.IsMultiline=true | MaxLineLengthExceeded=doesn't matter

Input

```csharp
var value = ↓service
    .GetClient()
    .GetRepository()
    .GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value =
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Right SyntaxNode.IsMultiline=true | MaxLineLengthExceeded=doesn't matter | Right SyntaxNode with Multiline trailing comment case

Input

```csharp
var value = ↓service.GetClient() /* multiline
    comment*/;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value = 
    service.GetClient() /* multiline
    comment*/;
```

### Right SyntaxNode.IsMultiline=false | MaxLineLengthExceeded=false | Middle SyntaxToken with Simple Comment

Input

```csharp
var value = /* keep */ service.GetValue();
```

Result
- Canonical=true
- ExpectedIndentCount=0
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value = /* keep */ service.GetValue();
```

### Right SyntaxNode.IsMultiline=false | MaxLineLengthExceeded=true | Middle SyntaxToken with Simple Comment

Input

```csharp
var value = /* keep */ ↓service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value = /* keep */ 
    service.GetValue();
```

### Right SyntaxNode.IsMultiline=false | MaxLineLengthExceeded=false | MiddleToken with Complex Trailing Comment

Input

```csharp
var value = /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
co*/↓service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value = /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
co*/
    service.GetClient().GetRepository().GetValue();
```

### Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Indentation=doesn't match

Input

```csharp
var value = 
service
    .GetClient()
    .GetRepository()
    .GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value =
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Indentation=matches

Input

```csharp
var value 
    = other;
```

Result
- Canonical=true
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value 
    = other;
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Indentation=doesn't match

Input

```csharp
var value
= service
    .GetClient()
    .GetRepository()
    .GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value
    = service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Left SyntaxNode with Single-line trailing comment case

Input

```csharp
var value /* multiline comment*/
    = service.GetClient();
```

Result
- Canonical=true
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value /* multiline comment*/
    = service.GetClient();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Left SyntaxNode with Multiline trailing comment case

Input

```csharp
var value /* multiline
co*/↓= service.GetClient();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var value /* multiline
co*/
    = service.GetClient();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | Middle SyntaxToken with Simple Comment

Input

```csharp
var value 
    = /* keep */ service.GetValue();
```

Result
- Canonical=true
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value 
    = /* keep */ service.GetValue();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | MiddleToken with Complex Trailing Comment

Input

```csharp
var value 
    = /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
co*/service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value 
    /*comment1
        comment2
    comment3*/ /* comment4
    comment5
        comment6*/ /*comment7
        comment8
    co*/
    = service.GetClient().GetRepository().GetValue();
```

### Leading Middle Token | Right SyntaxNode.IsMultiline=doesn't matter | MaxLineLengthExceeded=doesn't matter | LeftToken and MiddleToken with Complex Trailing Comment

Input

```csharp
var value /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
co*/
    = /*comment9
    comment10
comment11*/ /* comment12
comment13
    comment14*/ /*comment15
    comment16
co*/service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=false

Full Canonical Form

```csharp
var value /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
co*/
    /*comment9
        comment10
    comment11*/ /* comment12
    comment13
        comment14*/ /*comment15
        comment16
    co*/
    = service.GetClient().GetRepository().GetValue();
```


## Declarations Family

SyntaxKinds: `VariableDeclaration`, `VariableDeclarator`, `LocalDeclarationStatement`, `FieldDeclaration`

Syntax classes: `VariableDeclarationSyntax`, `VariableDeclaratorSyntax`, `LocalDeclarationStatementSyntax`, `FieldDeclarationSyntax`

Map to `Left Middle Right` Family, where `,` is a middle token, but next line is mandatory for the right side regardless multiline or max line length.

Input

```csharp
var first = 1, ↓second = 2;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var first = 1, 
    second = 2;
```

## Deconstruction Declaration

### Deconstruction Declaration | Single-line

SyntaxKinds: `DeclarationExpression`, tuple left-hand side, `LocalDeclarationStatement`

Syntax classes: `DeclarationExpressionSyntax`, `TupleExpressionSyntax`, `LocalDeclarationStatementSyntax`

Input

```csharp
var (first, second) = (left, right);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var (first, second) = (left, right);
```

### Deconstruction Declaration | Multiline

SyntaxKinds: `DeclarationExpression`, tuple left-hand side, `LocalDeclarationStatement`

Syntax classes: `DeclarationExpressionSyntax`, `TupleExpressionSyntax`, `LocalDeclarationStatementSyntax`

Input

```csharp
var (first, second) = (service.GetClient().GetRepository().GetValue(), fallbackValue);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var (first, second) =
    (
        service
            .GetClient()
            .GetRepository()
            .GetValue(),
        fallbackValue
    );
```

### Deconstruction Declaration | Simple Comment

SyntaxKinds: `DeclarationExpression`, tuple left-hand side, `LocalDeclarationStatement`

Syntax classes: `DeclarationExpressionSyntax`, `TupleExpressionSyntax`, `LocalDeclarationStatementSyntax`

Input

```csharp
var (first, second) = (/* keep */ firstValue, secondValue);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var (first, second) =
    (
        /* keep */ firstValue,
        secondValue
    );
```

### Deconstruction Declaration | Complex Comment

SyntaxKinds: `DeclarationExpression`, tuple left-hand side, `LocalDeclarationStatement`

Syntax classes: `DeclarationExpressionSyntax`, `TupleExpressionSyntax`, `LocalDeclarationStatementSyntax`

Input

```csharp
var (first, second) = (firstValue, /* next */ secondValue, thirdValue /* trailing */);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
var (first, second) =
    (
        firstValue,
        /* next */ secondValue,
        thirdValue
        /* trailing */
    );
```

## Deconstruction Assignment

### Deconstruction Assignment | Single-line

SyntaxKinds: `SimpleAssignmentExpression`, tuple left-hand side

Syntax classes: `AssignmentExpressionSyntax`, `TupleExpressionSyntax`

Input

```csharp
(first, second) = (left, right);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second) = (left, right);
```

### Deconstruction Assignment | Multiline

SyntaxKinds: `SimpleAssignmentExpression`, tuple left-hand side

Syntax classes: `AssignmentExpressionSyntax`, `TupleExpressionSyntax`

Input

```csharp
(first, second) = (service.GetClient().GetRepository().GetValue(), fallbackValue);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second) =
    (
        service
            .GetClient()
            .GetRepository()
            .GetValue(),
        fallbackValue
    );
```

### Deconstruction Assignment | Simple Comment

SyntaxKinds: `SimpleAssignmentExpression`, tuple left-hand side

Syntax classes: `AssignmentExpressionSyntax`, `TupleExpressionSyntax`

Input

```csharp
(first, second) = (/* keep */ firstValue, secondValue);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second) =
    (
        /* keep */ firstValue,
        secondValue
    );
```

### Deconstruction Assignment | Complex Comment

SyntaxKinds: `SimpleAssignmentExpression`, tuple left-hand side

Syntax classes: `AssignmentExpressionSyntax`, `TupleExpressionSyntax`

Input

```csharp
(first, second) = (firstValue, /* next */ secondValue, thirdValue /* trailing */);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second) =
    (
        firstValue,
        /* next */ secondValue,
        thirdValue
        /* trailing */
    );
```

## Local Ref Declaration

### Local Ref Declaration | Single-line

SyntaxKinds: local declaration with `ref` value anchor

Syntax classes: `LocalDeclarationStatementSyntax`, `RefTypeSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
ref int value = ref storage;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref int value = ref storage;
```

### Local Ref Declaration | Multiline

SyntaxKinds: local declaration with `ref` value anchor

Syntax classes: `LocalDeclarationStatementSyntax`, `RefTypeSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
ref int value = ref service.GetClient().GetRepository().GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref int value =
    ref service
        .GetClient()
        .GetRepository()
        .GetValueReference();
```

### Local Ref Declaration | Simple Comment

SyntaxKinds: local declaration with `ref` value anchor

Syntax classes: `LocalDeclarationStatementSyntax`, `RefTypeSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
ref int value = ref /* keep */ service.GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref int value =
    ref /* keep */ service.GetValueReference();
```

### Local Ref Declaration | Complex Comment

SyntaxKinds: local declaration with `ref` value anchor

Syntax classes: `LocalDeclarationStatementSyntax`, `RefTypeSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
ref int value = ref service.GetClient() /* hop */ .GetRepository().GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref int value =
    ref service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValueReference();
```

## Local Ref Assignment

### Local Ref Assignment | Single-line

SyntaxKinds: assignment with `ref` value anchor

Syntax classes: `AssignmentExpressionSyntax`, `RefExpressionSyntax`

Input

```csharp
value = ref storage;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value = ref storage;
```

### Local Ref Assignment | Multiline

SyntaxKinds: assignment with `ref` value anchor

Syntax classes: `AssignmentExpressionSyntax`, `RefExpressionSyntax`

Input

```csharp
value = ref service.GetClient().GetRepository().GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value =
    ref service
        .GetClient()
        .GetRepository()
        .GetValueReference();
```

### Local Ref Assignment | Simple Comment

SyntaxKinds: assignment with `ref` value anchor

Syntax classes: `AssignmentExpressionSyntax`, `RefExpressionSyntax`

Input

```csharp
value = ref /* keep */ service.GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value =
    ref /* keep */ service.GetValueReference();
```

### Local Ref Assignment | Complex Comment

SyntaxKinds: assignment with `ref` value anchor

Syntax classes: `AssignmentExpressionSyntax`, `RefExpressionSyntax`

Input

```csharp
value = ref service.GetClient() /* hop */ .GetRepository().GetValueReference();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value =
    ref service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValueReference();
```

## Return Statement Host

### Return Statement Host | Single-line

SyntaxKinds: `ReturnStatement`

Syntax classes: `ReturnStatementSyntax`

Input

```csharp
return value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
return value;
```

### Return Statement Host | Multiline

SyntaxKinds: `ReturnStatement`

Syntax classes: `ReturnStatementSyntax`

Input

```csharp
return service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
return
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Return Statement Host | Simple Comment

SyntaxKinds: `ReturnStatement`

Syntax classes: `ReturnStatementSyntax`

Input

```csharp
return /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
return
    /* keep */ service.GetValue();
```

### Return Statement Host | Complex Comment

SyntaxKinds: `ReturnStatement`

Syntax classes: `ReturnStatementSyntax`

Input

```csharp
return service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
return
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Yield Return Statement Host

### Yield Return Statement Host | Single-line

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield return value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield return value;
```

### Yield Return Statement Host | Multiline

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield return service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield return
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Yield Return Statement Host | Simple Comment

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield return /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield return
    /* keep */ service.GetValue();
```

### Yield Return Statement Host | Complex Comment

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield return service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield return
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Yield Break Statement

### Yield Break Statement | Single-line

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield break;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield break;
```

### Yield Break Statement | Multiline

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
yield break;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
yield break;
```

Note: `yield break;` has no value body, so there is no promoted multiline value form.

### Yield Break Statement | Simple Comment

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
/* keep */ yield break;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* keep */ yield break;
```

### Yield Break Statement | Complex Comment

SyntaxKinds: `YieldStatement`

Syntax classes: `YieldStatementSyntax`

Input

```csharp
/* before */ yield break; /* after */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* before */ yield break; /* after */
```

## Invocation Expression

### Invocation Expression | Single-line

SyntaxKinds: `InvocationExpression`

Syntax classes: `InvocationExpressionSyntax`

Input

```csharp
GetValue(first, second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(first, second)
```

### Invocation Expression | Multiline

SyntaxKinds: `InvocationExpression`

Syntax classes: `InvocationExpressionSyntax`

Input

```csharp
GetValue(firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    firstArgument,
    secondArgument,
    thirdArgument
)
```

### Invocation Expression | Simple Comment

SyntaxKinds: `InvocationExpression`

Syntax classes: `InvocationExpressionSyntax`

Input

```csharp
GetValue(/* keep */ firstArgument, secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* keep */ firstArgument,
    secondArgument
)
```

### Invocation Expression | Complex Comment

SyntaxKinds: `InvocationExpression`

Syntax classes: `InvocationExpressionSyntax`

Input

```csharp
GetValue(firstArgument, /* next */ secondArgument, thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
)
```

## Argument List

### Argument List | Single-line

SyntaxKinds: `ArgumentList`

Syntax classes: `ArgumentListSyntax`

Input

```csharp
(first, second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second)
```

### Argument List | Multiline

SyntaxKinds: `ArgumentList`

Syntax classes: `ArgumentListSyntax`

Input

```csharp
(firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    firstArgument,
    secondArgument,
    thirdArgument
)
```

### Argument List | Simple Comment

SyntaxKinds: `ArgumentList`

Syntax classes: `ArgumentListSyntax`

Input

```csharp
(/* keep */ firstArgument, secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    /* keep */ firstArgument,
    secondArgument
)
```

### Argument List | Complex Comment

SyntaxKinds: `ArgumentList`

Syntax classes: `ArgumentListSyntax`

Input

```csharp
(firstArgument, /* next */ secondArgument, thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
)
```

## Positional Argument

### Positional Argument | Single-line

SyntaxKinds: `Argument`

Syntax classes: `ArgumentSyntax`

Input

```csharp
firstArgument
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
firstArgument
```

### Positional Argument | Multiline

SyntaxKinds: `Argument`

Syntax classes: `ArgumentSyntax`

Input

```csharp
service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Positional Argument | Simple Comment

SyntaxKinds: `Argument`

Syntax classes: `ArgumentSyntax`

Input

```csharp
/* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* keep */ service.GetValue()
```

### Positional Argument | Complex Comment

SyntaxKinds: `Argument`

Syntax classes: `ArgumentSyntax`

Input

```csharp
service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Named Argument

### Named Argument | Single-line

SyntaxKinds: `Argument`, `NameColon`

Syntax classes: `ArgumentSyntax`, `NameColonSyntax`

Input

```csharp
name: value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
name: value
```

### Named Argument | Multiline

SyntaxKinds: `Argument`, `NameColon`

Syntax classes: `ArgumentSyntax`, `NameColonSyntax`

Input

```csharp
name: service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
name:
    service
        .GetClient()
        .GetRepository()
        .GetValue()
```

### Named Argument | Simple Comment

SyntaxKinds: `Argument`, `NameColon`

Syntax classes: `ArgumentSyntax`, `NameColonSyntax`

Input

```csharp
name: /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
name:
    /* keep */ service.GetValue()
```

### Named Argument | Complex Comment

SyntaxKinds: `Argument`, `NameColon`

Syntax classes: `ArgumentSyntax`, `NameColonSyntax`

Input

```csharp
name: service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
name:
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
```

## Await-Wrapped Invocation

### Await-Wrapped Invocation | Single-line

SyntaxKinds: `AwaitExpression`, `InvocationExpression`

Syntax classes: `AwaitExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
await GetValueAsync(first, second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await GetValueAsync(first, second)
```

### Await-Wrapped Invocation | Multiline

SyntaxKinds: `AwaitExpression`, `InvocationExpression`

Syntax classes: `AwaitExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
await service.GetClient().GetRepository().GetValueAsync(firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await service
    .GetClient()
    .GetRepository()
    .GetValueAsync(
        firstArgument,
        secondArgument,
        thirdArgument
    )
```

### Await-Wrapped Invocation | Simple Comment

SyntaxKinds: `AwaitExpression`, `InvocationExpression`

Syntax classes: `AwaitExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
await GetValueAsync(/* keep */ firstArgument, secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await GetValueAsync(
    /* keep */ firstArgument,
    secondArgument
)
```

### Await-Wrapped Invocation | Complex Comment

SyntaxKinds: `AwaitExpression`, `InvocationExpression`

Syntax classes: `AwaitExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
await service.GetClient() /* hop */ .GetValueAsync(firstArgument, /* next */ secondArgument, thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await service
    .GetClient()
    /* hop */
    .GetValueAsync(
        firstArgument,
        /* next */ secondArgument,
    thirdArgument
        /* trailing */
    )
```

## Await Expression Leading Part

### Await Expression Leading Part | Single-line

SyntaxKinds: `AwaitExpression`

Syntax classes: `AwaitExpressionSyntax`

Input

```csharp
await valueTask
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await valueTask
```

### Await Expression Leading Part | Multiline

SyntaxKinds: `AwaitExpression`

Syntax classes: `AwaitExpressionSyntax`

Input

```csharp
await service.GetClient().GetRepository().GetValueAsync()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await service
    .GetClient()
    .GetRepository()
    .GetValueAsync()
```

### Await Expression Leading Part | Simple Comment

SyntaxKinds: `AwaitExpression`

Syntax classes: `AwaitExpressionSyntax`

Input

```csharp
await /* keep */ service.GetValueAsync()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await /* keep */ service.GetValueAsync()
```

### Await Expression Leading Part | Complex Comment

SyntaxKinds: `AwaitExpression`

Syntax classes: `AwaitExpressionSyntax`

Input

```csharp
await service.GetClient() /* hop */ .GetRepository().GetValueAsync()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValueAsync()
```

## Cast Expression

### Cast Expression | Single-line

SyntaxKinds: `CastExpression`

Syntax classes: `CastExpressionSyntax`

Input

```csharp
(Type)value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(Type)value
```

### Cast Expression | Multiline

SyntaxKinds: `CastExpression`

Syntax classes: `CastExpressionSyntax`

Input

```csharp
(Type)service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(Type)
    service
        .GetClient()
        .GetRepository()
        .GetValue()
```

### Cast Expression | Simple Comment

SyntaxKinds: `CastExpression`

Syntax classes: `CastExpressionSyntax`

Input

```csharp
(Type)/* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(Type)
    /* keep */ service.GetValue()
```

### Cast Expression | Complex Comment

SyntaxKinds: `CastExpression`

Syntax classes: `CastExpressionSyntax`

Input

```csharp
(Type)service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(Type)
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
```

## TypeOf Expression

### TypeOf Expression | Single-line

SyntaxKinds: `TypeOfExpression`

Syntax classes: `TypeOfExpressionSyntax`

Input

```csharp
typeof(MyType)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
typeof(MyType)
```

### TypeOf Expression | Multiline

SyntaxKinds: `TypeOfExpression`

Syntax classes: `TypeOfExpressionSyntax`

Input

```csharp
typeof(Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
typeof(
    Dictionary<
        VeryLongTypeNameOne,
        VeryLongTypeNameTwo,
        VeryLongTypeNameThree
    >
)
```

### TypeOf Expression | Simple Comment

SyntaxKinds: `TypeOfExpression`

Syntax classes: `TypeOfExpressionSyntax`

Input

```csharp
typeof(/* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
typeof(
    /* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>
)
```

### TypeOf Expression | Complex Comment

SyntaxKinds: `TypeOfExpression`

Syntax classes: `TypeOfExpressionSyntax`

Input

```csharp
typeof(Dictionary<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
typeof(
    Dictionary<
        VeryLongTypeNameOne,
        /* next */ VeryLongTypeNameTwo,
        VeryLongTypeNameThree
        /* trailing */
    >
)
```

## NameOf Expression

### NameOf Expression | Single-line

SyntaxKinds: `NameOfExpression`

Syntax classes: `NameOfExpressionSyntax`

Input

```csharp
nameof(GetValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
nameof(GetValue)
```

### NameOf Expression | Multiline

SyntaxKinds: `NameOfExpression`

Syntax classes: `NameOfExpressionSyntax`

Input

```csharp
nameof(service.GetClient().GetRepository().GetValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
nameof(
    service
        .GetClient()
        .GetRepository()
        .GetValue
)
```

### NameOf Expression | Simple Comment

SyntaxKinds: `NameOfExpression`

Syntax classes: `NameOfExpressionSyntax`

Input

```csharp
nameof(/* keep */ service.GetValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
nameof(
    /* keep */ service.GetValue
)
```

### NameOf Expression | Complex Comment

SyntaxKinds: `NameOfExpression`

Syntax classes: `NameOfExpressionSyntax`

Input

```csharp
nameof(service.GetClient() /* hop */ .GetRepository().GetValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
nameof(
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue
)
```

## SizeOf Expression

### SizeOf Expression | Single-line

SyntaxKinds: `SizeOfExpression`

Syntax classes: `SizeOfExpressionSyntax`

Input

```csharp
sizeof(int)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
sizeof(int)
```

### SizeOf Expression | Multiline

SyntaxKinds: `SizeOfExpression`

Syntax classes: `SizeOfExpressionSyntax`

Input

```csharp
sizeof(Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
sizeof(
    Dictionary<
        VeryLongTypeNameOne,
        VeryLongTypeNameTwo,
        VeryLongTypeNameThree
    >
)
```

### SizeOf Expression | Simple Comment

SyntaxKinds: `SizeOfExpression`

Syntax classes: `SizeOfExpressionSyntax`

Input

```csharp
sizeof(/* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
sizeof(
    /* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>
)
```

### SizeOf Expression | Complex Comment

SyntaxKinds: `SizeOfExpression`

Syntax classes: `SizeOfExpressionSyntax`

Input

```csharp
sizeof(Dictionary<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
sizeof(
    Dictionary<
        VeryLongTypeNameOne,
        /* next */ VeryLongTypeNameTwo,
        VeryLongTypeNameThree
        /* trailing */
    >
)
```

## Default Expression

### Default Expression | Single-line

SyntaxKinds: `DefaultExpression`

Syntax classes: `DefaultExpressionSyntax`

Input

```csharp
default(MyType)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
default(MyType)
```

### Default Expression | Multiline

SyntaxKinds: `DefaultExpression`

Syntax classes: `DefaultExpressionSyntax`

Input

```csharp
default(Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
default(
    Dictionary<
        VeryLongTypeNameOne,
        VeryLongTypeNameTwo,
        VeryLongTypeNameThree
    >
)
```

### Default Expression | Simple Comment

SyntaxKinds: `DefaultExpression`

Syntax classes: `DefaultExpressionSyntax`

Input

```csharp
default(/* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
default(
    /* keep */ Dictionary<VeryLongTypeNameOne, VeryLongTypeNameTwo>
)
```

### Default Expression | Complex Comment

SyntaxKinds: `DefaultExpression`

Syntax classes: `DefaultExpressionSyntax`

Input

```csharp
default(Dictionary<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
default(
    Dictionary<
        VeryLongTypeNameOne,
        /* next */ VeryLongTypeNameTwo,
        VeryLongTypeNameThree
        /* trailing */
    >
)
```

## StackAlloc Array Creation

### StackAlloc Array Creation | Single-line

SyntaxKinds: `StackAllocArrayCreationExpression`, initializer block

Syntax classes: `StackAllocArrayCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
stackalloc int[] { first, second }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
stackalloc int[] { first, second }
```

### StackAlloc Array Creation | Multiline

SyntaxKinds: `StackAllocArrayCreationExpression`, initializer block

Syntax classes: `StackAllocArrayCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
stackalloc int[] { firstArgument, secondArgument, thirdArgument, fourthArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
stackalloc int[]
{
    firstArgument,
    secondArgument,
    thirdArgument,
    fourthArgument
}
```

### StackAlloc Array Creation | Simple Comment

SyntaxKinds: `StackAllocArrayCreationExpression`, initializer block

Syntax classes: `StackAllocArrayCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
stackalloc int[] { /* keep */ firstArgument, secondArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
stackalloc int[]
{
    /* keep */ firstArgument,
    secondArgument
}
```

### StackAlloc Array Creation | Complex Comment

SyntaxKinds: `StackAllocArrayCreationExpression`, initializer block

Syntax classes: `StackAllocArrayCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
stackalloc int[] { firstArgument, /* next */ secondArgument, thirdArgument /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
stackalloc int[]
{
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
}
```

## Raw String Literal Value Block

### Raw String Literal Value Block | Single-line

SyntaxKinds: `MultiLineRawStringLiteralToken` under a value anchor

Syntax classes: `LiteralExpressionSyntax`

Input

```csharp
"single line"
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
"single line"
```

### Raw String Literal Value Block | Multiline

SyntaxKinds: `MultiLineRawStringLiteralToken` under a value anchor

Syntax classes: `LiteralExpressionSyntax`

Input

```csharp
"""
line one
line two
"""
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
"""
line one
line two
"""
```

### Raw String Literal Value Block | Simple Comment

SyntaxKinds: `MultiLineRawStringLiteralToken` under a value anchor

Syntax classes: `LiteralExpressionSyntax`

Input

```csharp
/* keep */ """
line one
"""
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* keep */
"""
line one
"""
```

### Raw String Literal Value Block | Complex Comment

SyntaxKinds: `MultiLineRawStringLiteralToken` under a value anchor

Syntax classes: `LiteralExpressionSyntax`

Input

```csharp
// before block
"""
line one
line two
"""
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
// before block
"""
line one
line two
"""
```

## Tuple Expression Block

### Tuple Expression Block | Single-line

SyntaxKinds: `TupleExpression`

Syntax classes: `TupleExpressionSyntax`

Input

```csharp
(firstValue, secondValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(firstValue, secondValue)
```

### Tuple Expression Block | Multiline

SyntaxKinds: `TupleExpression`

Syntax classes: `TupleExpressionSyntax`

Input

```csharp
(service.GetClient().GetRepository().GetValue(), fallbackValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    service
        .GetClient()
        .GetRepository()
        .GetValue(),
    fallbackValue
)
```

### Tuple Expression Block | Simple Comment

SyntaxKinds: `TupleExpression`

Syntax classes: `TupleExpressionSyntax`

Input

```csharp
(/* keep */ firstValue, secondValue)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    /* keep */ firstValue,
    secondValue
)
```

### Tuple Expression Block | Complex Comment

SyntaxKinds: `TupleExpression`

Syntax classes: `TupleExpressionSyntax`

Input

```csharp
(firstValue, /* next */ secondValue, thirdValue /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    firstValue,
    /* next */ secondValue,
    thirdValue
    /* trailing */
)
```

## Collection Expression Block

### Collection Expression Block | Single-line

SyntaxKinds: `CollectionExpression`

Syntax classes: `CollectionExpressionSyntax`

Input

```csharp
[firstValue, secondValue]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[firstValue, secondValue]
```

### Collection Expression Block | Multiline

SyntaxKinds: `CollectionExpression`

Syntax classes: `CollectionExpressionSyntax`

Input

```csharp
[firstArgument, secondArgument, thirdArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    firstArgument,
    secondArgument,
    thirdArgument
]
```

### Collection Expression Block | Simple Comment

SyntaxKinds: `CollectionExpression`

Syntax classes: `CollectionExpressionSyntax`

Input

```csharp
[/* keep */ firstArgument, secondArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    /* keep */ firstArgument,
    secondArgument
]
```

### Collection Expression Block | Complex Comment

SyntaxKinds: `CollectionExpression`

Syntax classes: `CollectionExpressionSyntax`

Input

```csharp
[firstArgument, /* next */ secondArgument, thirdArgument /* trailing */]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
]
```

## Member-Access Chain

### Member-Access Chain | Single-line

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service.GetValue()
```

### Member-Access Chain | Multiline

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Member-Access Chain | Simple Comment

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service /* keep */ .GetClient().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    /* keep */
    .GetClient()
    .GetValue()
```

### Member-Access Chain | Complex Comment

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient() /* next */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* next */
    .GetRepository()
    .GetValue()
```

## Conditional-Access Chain

### Conditional-Access Chain | Single-line

SyntaxKinds: `ConditionalAccessExpression`, `MemberBindingExpression`

Syntax classes: `ConditionalAccessExpressionSyntax`, `MemberBindingExpressionSyntax`

Input

```csharp
service?.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service?.GetValue()
```

### Conditional-Access Chain | Multiline

SyntaxKinds: `ConditionalAccessExpression`, `MemberBindingExpression`

Syntax classes: `ConditionalAccessExpressionSyntax`, `MemberBindingExpressionSyntax`

Input

```csharp
service?.GetClient()?.GetRepository()?.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    ?.GetClient()
    ?.GetRepository()
    ?.GetValue()
```

### Conditional-Access Chain | Simple Comment

SyntaxKinds: `ConditionalAccessExpression`, `MemberBindingExpression`

Syntax classes: `ConditionalAccessExpressionSyntax`, `MemberBindingExpressionSyntax`

Input

```csharp
service /* keep */ ?.GetClient()?.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    /* keep */
    ?.GetClient()
    ?.GetValue()
```

### Conditional-Access Chain | Complex Comment

SyntaxKinds: `ConditionalAccessExpression`, `MemberBindingExpression`

Syntax classes: `ConditionalAccessExpressionSyntax`, `MemberBindingExpressionSyntax`

Input

```csharp
service?.GetClient() /* next */ ?.GetRepository()?.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    ?.GetClient()
    /* next */
    ?.GetRepository()
    ?.GetValue()
```

## Pointer Member-Access Chain

### Pointer Member-Access Chain | Single-line

SyntaxKinds: `PointerMemberAccessExpression`

Syntax classes: `PointerMemberAccessExpressionSyntax`

Input

```csharp
pointer->Value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
pointer->Value
```

### Pointer Member-Access Chain | Multiline

SyntaxKinds: `PointerMemberAccessExpression`

Syntax classes: `PointerMemberAccessExpressionSyntax`

Input

```csharp
pointer->First->Second->Third
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
pointer
    ->First
    ->Second
    ->Third
```

### Pointer Member-Access Chain | Simple Comment

SyntaxKinds: `PointerMemberAccessExpression`

Syntax classes: `PointerMemberAccessExpressionSyntax`

Input

```csharp
pointer /* keep */ ->First->Second
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
pointer
    /* keep */
    ->First
    ->Second
```

### Pointer Member-Access Chain | Complex Comment

SyntaxKinds: `PointerMemberAccessExpression`

Syntax classes: `PointerMemberAccessExpressionSyntax`

Input

```csharp
pointer->First /* next */ ->Second->Third
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
pointer
    ->First
    /* next */
    ->Second
    ->Third
```

## Null-Forgiving Chain Hop

### Null-Forgiving Chain Hop | Single-line

SyntaxKinds: `SuppressNullableWarningExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
service!.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service!.GetValue()
```

### Null-Forgiving Chain Hop | Multiline

SyntaxKinds: `SuppressNullableWarningExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
service!.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    !.GetClient()
    .GetRepository()
    .GetValue()
```

### Null-Forgiving Chain Hop | Simple Comment

SyntaxKinds: `SuppressNullableWarningExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
service /* keep */ !.GetClient().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    /* keep */
    !.GetClient()
    .GetValue()
```

### Null-Forgiving Chain Hop | Complex Comment

SyntaxKinds: `SuppressNullableWarningExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
service!.GetClient() /* next */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    !.GetClient()
    /* next */
    .GetRepository()
    .GetValue()
```

## Element-Access Chain Block

### Element-Access Chain Block | Single-line

SyntaxKinds: `ElementAccessExpression`, `BracketedArgumentList`

Syntax classes: `ElementAccessExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service[index].GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service[index].GetValue()
```

### Element-Access Chain Block | Multiline

SyntaxKinds: `ElementAccessExpression`, `BracketedArgumentList`

Syntax classes: `ElementAccessExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service.GetClients(firstArgument, secondArgument, thirdArgument)[firstArgument, secondArgument, thirdArgument].GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClients(
        firstArgument,
        secondArgument,
        thirdArgument
    )[
        firstArgument,
        secondArgument,
        thirdArgument
    ]
    .GetValue()
```

### Element-Access Chain Block | Simple Comment

SyntaxKinds: `ElementAccessExpression`, `BracketedArgumentList`

Syntax classes: `ElementAccessExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service[firstArgument /* keep */, secondArgument].GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service[
    firstArgument /* keep */,
    secondArgument
]
.GetValue()
```

### Element-Access Chain Block | Complex Comment

SyntaxKinds: `ElementAccessExpression`, `BracketedArgumentList`

Syntax classes: `ElementAccessExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service[firstArgument, /* next */ secondArgument, thirdArgument /* trailing */].GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service[
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
]
.GetValue()
```

## Conditional Element-Access Chain Block

### Conditional Element-Access Chain Block | Single-line

SyntaxKinds: `ConditionalAccessExpression`, `ElementBindingExpression`, `BracketedArgumentList`

Syntax classes: `ConditionalAccessExpressionSyntax`, `ElementBindingExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service?[index]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service?[index]
```

### Conditional Element-Access Chain Block | Multiline

SyntaxKinds: `ConditionalAccessExpression`, `ElementBindingExpression`, `BracketedArgumentList`

Syntax classes: `ConditionalAccessExpressionSyntax`, `ElementBindingExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service?.GetClients(firstArgument, secondArgument, thirdArgument)?[firstArgument, secondArgument, thirdArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    ?.GetClients(
        firstArgument,
        secondArgument,
        thirdArgument
    )?[
        firstArgument,
        secondArgument,
        thirdArgument
    ]
```

### Conditional Element-Access Chain Block | Simple Comment

SyntaxKinds: `ConditionalAccessExpression`, `ElementBindingExpression`, `BracketedArgumentList`

Syntax classes: `ConditionalAccessExpressionSyntax`, `ElementBindingExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service?[firstArgument /* keep */, secondArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service?[
    firstArgument /* keep */,
    secondArgument
]
```

### Conditional Element-Access Chain Block | Complex Comment

SyntaxKinds: `ConditionalAccessExpression`, `ElementBindingExpression`, `BracketedArgumentList`

Syntax classes: `ConditionalAccessExpressionSyntax`, `ElementBindingExpressionSyntax`, `BracketedArgumentListSyntax`

Input

```csharp
service?[firstArgument, /* next */ secondArgument, thirdArgument /* trailing */]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service?[
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
]
```

## Arithmetic Expression

### Arithmetic Expression | Single-line

SyntaxKinds: `AddExpression`, `SubtractExpression`, `MultiplyExpression`, `DivideExpression`, `ModuloExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + suffix
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix + suffix
```

### Arithmetic Expression | Multiline

SyntaxKinds: `AddExpression`, `SubtractExpression`, `MultiplyExpression`, `DivideExpression`, `ModuloExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Arithmetic Expression | Simple Comment

SyntaxKinds: `AddExpression`, `SubtractExpression`, `MultiplyExpression`, `DivideExpression`, `ModuloExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ /* keep */ service.GetValue()
```

### Arithmetic Expression | Complex Comment

SyntaxKinds: `AddExpression`, `SubtractExpression`, `MultiplyExpression`, `DivideExpression`, `ModuloExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## String Concatenation Expression

### String Concatenation Expression | Single-line

SyntaxKinds: `AddExpression` with string operands

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + suffix
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix + suffix
```

### String Concatenation Expression | Multiline

SyntaxKinds: `AddExpression` with string operands

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### String Concatenation Expression | Simple Comment

SyntaxKinds: `AddExpression` with string operands

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ /* keep */ service.GetValue()
```

### String Concatenation Expression | Complex Comment

SyntaxKinds: `AddExpression` with string operands

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
prefix + service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
prefix
+ service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Boolean Expression

### Boolean Expression | Single-line

SyntaxKinds: `LogicalAndExpression`, `LogicalOrExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first && second
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first && second
```

### Boolean Expression | Multiline

SyntaxKinds: `LogicalAndExpression`, `LogicalOrExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first && service.GetClient().GetRepository().IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
&& service
    .GetClient()
    .GetRepository()
    .IsReady
```

### Boolean Expression | Simple Comment

SyntaxKinds: `LogicalAndExpression`, `LogicalOrExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first && /* keep */ service.IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
&& /* keep */ service.IsReady
```

### Boolean Expression | Complex Comment

SyntaxKinds: `LogicalAndExpression`, `LogicalOrExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first && service.GetClient() /* hop */ .GetRepository().IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
&& service
    .GetClient()
    /* hop */
    .GetRepository()
    .IsReady
```

## Coalesce Expression

### Coalesce Expression | Single-line

SyntaxKinds: `CoalesceExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first ?? second
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first ?? second
```

### Coalesce Expression | Multiline

SyntaxKinds: `CoalesceExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first ?? service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
?? service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Coalesce Expression | Simple Comment

SyntaxKinds: `CoalesceExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first ?? /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
?? /* keep */ service.GetValue()
```

### Coalesce Expression | Complex Comment

SyntaxKinds: `CoalesceExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
first ?? service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
first
?? service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Is Expression

### Is Expression | Single-line

SyntaxKinds: `IsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
value is Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is Person
```

### Is Expression | Multiline

SyntaxKinds: `IsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
service.GetClient().GetRepository().GetValue() is Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .GetValue()
is Person
```

### Is Expression | Simple Comment

SyntaxKinds: `IsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
value is /* keep */ Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value
is /* keep */ Person
```

### Is Expression | Complex Comment

SyntaxKinds: `IsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
service.GetClient() /* hop */ .GetRepository().GetValue() is Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
is Person
```

## As Expression

### As Expression | Single-line

SyntaxKinds: `AsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
value as Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value as Person
```

### As Expression | Multiline

SyntaxKinds: `AsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
service.GetClient().GetRepository().GetValue() as Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .GetValue()
as Person
```

### As Expression | Simple Comment

SyntaxKinds: `AsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
value as /* keep */ Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value
as /* keep */ Person
```

### As Expression | Complex Comment

SyntaxKinds: `AsExpression`

Syntax classes: `BinaryExpressionSyntax`

Input

```csharp
service.GetClient() /* hop */ .GetRepository().GetValue() as Person
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
as Person
```

## Ternary Conditional Expression

### Ternary Conditional Expression | Single-line

SyntaxKinds: `ConditionalExpression`

Syntax classes: `ConditionalExpressionSyntax`

Input

```csharp
condition ? first : second
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
condition ? first : second
```

### Ternary Conditional Expression | Multiline

SyntaxKinds: `ConditionalExpression`

Syntax classes: `ConditionalExpressionSyntax`

Input

```csharp
usePrimary ? primary.GetValue() : fallback.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
usePrimary
    ? primary.GetValue()
    : fallback.GetValue()
```

### Ternary Conditional Expression | Simple Comment

SyntaxKinds: `ConditionalExpression`

Syntax classes: `ConditionalExpressionSyntax`

Input

```csharp
usePrimary ? /* keep */ primary.GetValue() : fallback.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
usePrimary
    ? /* keep */ primary.GetValue()
    : fallback.GetValue()
```

### Ternary Conditional Expression | Complex Comment

SyntaxKinds: `ConditionalExpression`

Syntax classes: `ConditionalExpressionSyntax`

Input

```csharp
usePrimary ? primary.GetValue() /* true */ : fallback.GetValue() /* false */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
usePrimary
    ? primary.GetValue() /* true */
    : fallback.GetValue() /* false */
```

## Prefix Unary Expression

### Prefix Unary Expression | Single-line

SyntaxKinds: prefix unary kinds including `LogicalNotExpression`, `UnaryMinusExpression`, `UnaryPlusExpression`, `BitwiseNotExpression`

Syntax classes: `PrefixUnaryExpressionSyntax`

Input

```csharp
!ready
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
!ready
```

### Prefix Unary Expression | Multiline

SyntaxKinds: prefix unary kinds including `LogicalNotExpression`, `UnaryMinusExpression`, `UnaryPlusExpression`, `BitwiseNotExpression`

Syntax classes: `PrefixUnaryExpressionSyntax`

Input

```csharp
!service.GetClient().GetRepository().IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
!service
    .GetClient()
    .GetRepository()
    .IsReady
```

### Prefix Unary Expression | Simple Comment

SyntaxKinds: prefix unary kinds including `LogicalNotExpression`, `UnaryMinusExpression`, `UnaryPlusExpression`, `BitwiseNotExpression`

Syntax classes: `PrefixUnaryExpressionSyntax`

Input

```csharp
!/* keep */ service.IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
!/* keep */ service.IsReady
```

### Prefix Unary Expression | Complex Comment

SyntaxKinds: prefix unary kinds including `LogicalNotExpression`, `UnaryMinusExpression`, `UnaryPlusExpression`, `BitwiseNotExpression`

Syntax classes: `PrefixUnaryExpressionSyntax`

Input

```csharp
!service.GetClient() /* hop */ .GetRepository().IsReady
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
!service
    .GetClient()
    /* hop */
    .GetRepository()
    .IsReady
```

## Postfix Increment Expression

### Postfix Increment Expression | Single-line

SyntaxKinds: `PostIncrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value++
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value++
```

### Postfix Increment Expression | Multiline

SyntaxKinds: `PostIncrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value++
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value++
```

Note: postfix `++` does not create a structural multiline continuation case by itself.

### Postfix Increment Expression | Simple Comment

SyntaxKinds: `PostIncrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value /* keep */ ++
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value /* keep */ ++
```

### Postfix Increment Expression | Complex Comment

SyntaxKinds: `PostIncrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
/* before */ value++ /* after */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* before */ value++ /* after */
```

## Postfix Decrement Expression

### Postfix Decrement Expression | Single-line

SyntaxKinds: `PostDecrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value--
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value--
```

### Postfix Decrement Expression | Multiline

SyntaxKinds: `PostDecrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value--
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value--
```

Note: postfix `--` does not create a structural multiline continuation case by itself.

### Postfix Decrement Expression | Simple Comment

SyntaxKinds: `PostDecrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
value /* keep */ --
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value /* keep */ --
```

### Postfix Decrement Expression | Complex Comment

SyntaxKinds: `PostDecrementExpression`

Syntax classes: `PostfixUnaryExpressionSyntax`

Input

```csharp
/* before */ value-- /* after */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* before */ value-- /* after */
```

## Throw Expression

### Throw Expression | Single-line

SyntaxKinds: `ThrowExpression`

Syntax classes: `ThrowExpressionSyntax`

Input

```csharp
throw ex
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
throw ex
```

### Throw Expression | Multiline

SyntaxKinds: `ThrowExpression`

Syntax classes: `ThrowExpressionSyntax`

Input

```csharp
throw service.GetClient().GetRepository().CreateException()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
throw service
    .GetClient()
    .GetRepository()
    .CreateException()
```

### Throw Expression | Simple Comment

SyntaxKinds: `ThrowExpression`

Syntax classes: `ThrowExpressionSyntax`

Input

```csharp
throw /* keep */ service.CreateException()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
throw /* keep */ service.CreateException()
```

### Throw Expression | Complex Comment

SyntaxKinds: `ThrowExpression`

Syntax classes: `ThrowExpressionSyntax`

Input

```csharp
throw service.GetClient() /* hop */ .GetRepository().CreateException()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
throw service
    .GetClient()
    /* hop */
    .GetRepository()
    .CreateException()
```

## New Expression

### New Expression | Single-line

SyntaxKinds: `ObjectCreationExpression`, `ImplicitObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new Person(name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(name, age)
```

### New Expression | Multiline

SyntaxKinds: `ObjectCreationExpression`, `ImplicitObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new Person(service.GetName(), service.GetAge(), service.GetAddress())
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    service.GetName(),
    service.GetAge(),
    service.GetAddress()
)
```

### New Expression | Simple Comment

SyntaxKinds: `ObjectCreationExpression`, `ImplicitObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new Person(/* keep */ name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    /* keep */ name,
    age
)
```

### New Expression | Complex Comment

SyntaxKinds: `ObjectCreationExpression`, `ImplicitObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new Person(name, /* next */ age, address /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    name,
    /* next */ age,
    address
    /* trailing */
)
```

## Spread Element

### Spread Element | Single-line

SyntaxKinds: `SpreadElement`

Syntax classes: `SpreadElementSyntax`

Input

```csharp
[..items]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[..items]
```

### Spread Element | Multiline

SyntaxKinds: `SpreadElement`

Syntax classes: `SpreadElementSyntax`

Input

```csharp
[..service.GetClient().GetRepository().GetValues()]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    ..service
        .GetClient()
        .GetRepository()
        .GetValues()
]
```

### Spread Element | Simple Comment

SyntaxKinds: `SpreadElement`

Syntax classes: `SpreadElementSyntax`

Input

```csharp
[../* keep */ items]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    ../* keep */ items
]
```

### Spread Element | Complex Comment

SyntaxKinds: `SpreadElement`

Syntax classes: `SpreadElementSyntax`

Input

```csharp
[..service.GetClient() /* hop */ .GetRepository().GetValues()]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    ..service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValues()
]
```

## Ref Expression

### Ref Expression | Single-line

SyntaxKinds: `RefExpression`

Syntax classes: `RefExpressionSyntax`

Input

```csharp
ref value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref value
```

### Ref Expression | Multiline

SyntaxKinds: `RefExpression`

Syntax classes: `RefExpressionSyntax`

Input

```csharp
ref service.GetClient().GetRepository().GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref service
    .GetClient()
    .GetRepository()
    .GetValueReference()
```

### Ref Expression | Simple Comment

SyntaxKinds: `RefExpression`

Syntax classes: `RefExpressionSyntax`

Input

```csharp
ref /* keep */ service.GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref /* keep */ service.GetValueReference()
```

### Ref Expression | Complex Comment

SyntaxKinds: `RefExpression`

Syntax classes: `RefExpressionSyntax`

Input

```csharp
ref service.GetClient() /* hop */ .GetRepository().GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValueReference()
```

## In Argument Modifier

### In Argument Modifier | Single-line

SyntaxKinds: argument with `in` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
in value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
in value
```

### In Argument Modifier | Multiline

SyntaxKinds: argument with `in` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
in service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
in service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### In Argument Modifier | Simple Comment

SyntaxKinds: argument with `in` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
in /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
in /* keep */ service.GetValue()
```

### In Argument Modifier | Complex Comment

SyntaxKinds: argument with `in` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
in service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
in service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Out Argument Modifier

### Out Argument Modifier | Single-line

SyntaxKinds: argument with `out` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
out value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
out value
```

### Out Argument Modifier | Multiline

SyntaxKinds: argument with `out` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
out service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
out service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Out Argument Modifier | Simple Comment

SyntaxKinds: argument with `out` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
out /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
out /* keep */ service.GetValue()
```

### Out Argument Modifier | Complex Comment

SyntaxKinds: argument with `out` modifier

Syntax classes: `ArgumentSyntax`

Input

```csharp
out service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
out service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Ref Readonly Leading Part

### Ref Readonly Leading Part | Single-line

SyntaxKinds: `ref readonly` leading-part expression position

Syntax classes: `RefTypeSyntax` or modifier-bearing argument context

Input

```csharp
ref readonly value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref readonly value
```

### Ref Readonly Leading Part | Multiline

SyntaxKinds: `ref readonly` leading-part expression position

Syntax classes: `RefTypeSyntax` or modifier-bearing argument context

Input

```csharp
ref readonly service.GetClient().GetRepository().GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref readonly service
    .GetClient()
    .GetRepository()
    .GetValueReference()
```

### Ref Readonly Leading Part | Simple Comment

SyntaxKinds: `ref readonly` leading-part expression position

Syntax classes: `RefTypeSyntax` or modifier-bearing argument context

Input

```csharp
ref readonly /* keep */ service.GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref readonly /* keep */ service.GetValueReference()
```

### Ref Readonly Leading Part | Complex Comment

SyntaxKinds: `ref readonly` leading-part expression position

Syntax classes: `RefTypeSyntax` or modifier-bearing argument context

Input

```csharp
ref readonly service.GetClient() /* hop */ .GetRepository().GetValueReference()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ref readonly service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValueReference()
```

## Explicit Object Creation

### Explicit Object Creation | Single-line

SyntaxKinds: `ObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`

Input

```csharp
new Person(name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(name, age)
```

### Explicit Object Creation | Multiline

SyntaxKinds: `ObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`

Input

```csharp
new Person(service.GetName(), service.GetAge(), service.GetAddress())
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    service.GetName(),
    service.GetAge(),
    service.GetAddress()
)
```

### Explicit Object Creation | Simple Comment

SyntaxKinds: `ObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`

Input

```csharp
new Person(/* keep */ name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    /* keep */ name,
    age
)
```

### Explicit Object Creation | Complex Comment

SyntaxKinds: `ObjectCreationExpression`

Syntax classes: `ObjectCreationExpressionSyntax`

Input

```csharp
new Person(name, /* next */ age, address /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    name,
    /* next */ age,
    address
    /* trailing */
)
```

## Target-Typed New Expression

### Target-Typed New Expression | Single-line

SyntaxKinds: `ImplicitObjectCreationExpression`

Syntax classes: `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new(name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new(name, age)
```

### Target-Typed New Expression | Multiline

SyntaxKinds: `ImplicitObjectCreationExpression`

Syntax classes: `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new(service.GetName(), service.GetAge(), service.GetAddress())
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new(
    service.GetName(),
    service.GetAge(),
    service.GetAddress()
)
```

### Target-Typed New Expression | Simple Comment

SyntaxKinds: `ImplicitObjectCreationExpression`

Syntax classes: `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new(/* keep */ name, age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new(
    /* keep */ name,
    age
)
```

### Target-Typed New Expression | Complex Comment

SyntaxKinds: `ImplicitObjectCreationExpression`

Syntax classes: `ImplicitObjectCreationExpressionSyntax`

Input

```csharp
new(name, /* next */ age, address /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new(
    name,
    /* next */ age,
    address
    /* trailing */
)
```

## Object Initializer

### Object Initializer | Single-line

SyntaxKinds: object initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ Name = name, Age = age }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{ Name = name, Age = age }
```

### Object Initializer | Multiline

SyntaxKinds: object initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ Name = service.GetName(), Age = service.GetAge(), Address = service.GetAddress() }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    Name = service.GetName(),
    Age = service.GetAge(),
    Address = service.GetAddress()
}
```

### Object Initializer | Simple Comment

SyntaxKinds: object initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ /* keep */ Name = name, Age = age }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    /* keep */ Name = name,
    Age = age
}
```

### Object Initializer | Complex Comment

SyntaxKinds: object initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ Name = name, /* next */ Age = age, Address = address /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    Name = name,
    /* next */ Age = age,
    Address = address
    /* trailing */
}
```

## Collection Initializer

### Collection Initializer | Single-line

SyntaxKinds: collection initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ first, second }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{ first, second }
```

### Collection Initializer | Multiline

SyntaxKinds: collection initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ firstArgument, secondArgument, thirdArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    firstArgument,
    secondArgument,
    thirdArgument
}
```

### Collection Initializer | Simple Comment

SyntaxKinds: collection initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ /* keep */ firstArgument, secondArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    /* keep */ firstArgument,
    secondArgument
}
```

### Collection Initializer | Complex Comment

SyntaxKinds: collection initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ firstArgument, /* next */ secondArgument, thirdArgument /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
}
```

## Array Initializer

### Array Initializer | Single-line

SyntaxKinds: array initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ first, second }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{ first, second }
```

### Array Initializer | Multiline

SyntaxKinds: array initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ firstArgument, secondArgument, thirdArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    firstArgument,
    secondArgument,
    thirdArgument
}
```

### Array Initializer | Simple Comment

SyntaxKinds: array initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ /* keep */ firstArgument, secondArgument }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    /* keep */ firstArgument,
    secondArgument
}
```

### Array Initializer | Complex Comment

SyntaxKinds: array initializer block

Syntax classes: `InitializerExpressionSyntax`

Input

```csharp
{ firstArgument, /* next */ secondArgument, thirdArgument /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
}
```

## Anonymous Object Creation

### Anonymous Object Creation | Single-line

SyntaxKinds: `AnonymousObjectCreationExpression`

Syntax classes: `AnonymousObjectCreationExpressionSyntax`

Input

```csharp
new { Name = name, Age = age }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new { Name = name, Age = age }
```

### Anonymous Object Creation | Multiline

SyntaxKinds: `AnonymousObjectCreationExpression`

Syntax classes: `AnonymousObjectCreationExpressionSyntax`

Input

```csharp
new { Name = service.GetName(), Age = service.GetAge(), Address = service.GetAddress() }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new
{
    Name = service.GetName(),
    Age = service.GetAge(),
    Address = service.GetAddress()
}
```

### Anonymous Object Creation | Simple Comment

SyntaxKinds: `AnonymousObjectCreationExpression`

Syntax classes: `AnonymousObjectCreationExpressionSyntax`

Input

```csharp
new { /* keep */ Name = name, Age = age }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new
{
    /* keep */ Name = name,
    Age = age
}
```

### Anonymous Object Creation | Complex Comment

SyntaxKinds: `AnonymousObjectCreationExpression`

Syntax classes: `AnonymousObjectCreationExpressionSyntax`

Input

```csharp
new { Name = name, /* next */ Age = age, Address = address /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new
{
    Name = name,
    /* next */ Age = age,
    Address = address
    /* trailing */
}
```

## With Expression

### With Expression | Single-line

SyntaxKinds: `WithExpression`

Syntax classes: `WithExpressionSyntax`

Input

```csharp
person with { Name = name }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person with { Name = name }
```

### With Expression | Multiline

SyntaxKinds: `WithExpression`

Syntax classes: `WithExpressionSyntax`

Input

```csharp
person with { Name = service.GetClient().GetRepository().GetValue(), Address = address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person with
{
    Name =
        service
            .GetClient()
            .GetRepository()
            .GetValue(),
    Address = address
}
```

### With Expression | Simple Comment

SyntaxKinds: `WithExpression`

Syntax classes: `WithExpressionSyntax`

Input

```csharp
person with { /* keep */ Name = name, Address = address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person with
{
    /* keep */ Name = name,
    Address = address
}
```

### With Expression | Complex Comment

SyntaxKinds: `WithExpression`

Syntax classes: `WithExpressionSyntax`

Input

```csharp
person with { Name = name, /* next */ Address = address, Email = email /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person with
{
    Name = name,
    /* next */ Address = address,
    Email = email
    /* trailing */
}
```

## Enum Member Value

### Enum Member Value | Single-line

SyntaxKinds: `EnumMemberDeclaration`, `EqualsValueClause`

Syntax classes: `EnumMemberDeclarationSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
FirstValue = 1,
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
FirstValue = 1,
```

### Enum Member Value | Multiline

SyntaxKinds: `EnumMemberDeclaration`, `EqualsValueClause`

Syntax classes: `EnumMemberDeclarationSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
FirstValue = prefix + service.GetClient().GetRepository().GetValue(),
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
FirstValue =
    prefix
    + service
        .GetClient()
        .GetRepository()
        .GetValue(),
```

### Enum Member Value | Simple Comment

SyntaxKinds: `EnumMemberDeclaration`, `EqualsValueClause`

Syntax classes: `EnumMemberDeclarationSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
FirstValue = /* keep */ service.GetValue(),
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
FirstValue =
    /* keep */ service.GetValue(),
```

### Enum Member Value | Complex Comment

SyntaxKinds: `EnumMemberDeclaration`, `EqualsValueClause`

Syntax classes: `EnumMemberDeclarationSyntax`, `EqualsValueClauseSyntax`

Input

```csharp
FirstValue = prefix + service.GetClient() /* hop */ .GetRepository().GetValue(),
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
FirstValue =
    prefix
    + service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue(),
```

## Recursive Pattern

### Recursive Pattern | Single-line

SyntaxKinds: `RecursivePattern`

Syntax classes: `RecursivePatternSyntax`

Input

```csharp
person is Person { Name: name }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person is Person { Name: name }
```

### Recursive Pattern | Multiline

SyntaxKinds: `RecursivePattern`

Syntax classes: `RecursivePatternSyntax`

Input

```csharp
person is Person { Name: service.GetClient().GetRepository().GetValue(), Address: address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person is Person
{
    Name:
        service
            .GetClient()
            .GetRepository()
            .GetValue(),
    Address: address
}
```

### Recursive Pattern | Simple Comment

SyntaxKinds: `RecursivePattern`

Syntax classes: `RecursivePatternSyntax`

Input

```csharp
person is Person { /* keep */ Name: name, Address: address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person is Person
{
    /* keep */ Name: name,
    Address: address
}
```

### Recursive Pattern | Complex Comment

SyntaxKinds: `RecursivePattern`

Syntax classes: `RecursivePatternSyntax`

Input

```csharp
person is Person { Name: name, /* next */ Address: address, Id: id /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
person is Person
{
    Name: name,
    /* next */ Address: address,
    Id: id
    /* trailing */
}
```

## Property Pattern

### Property Pattern | Single-line

SyntaxKinds: `PropertyPatternClause`

Syntax classes: `PropertyPatternClauseSyntax`

Input

```csharp
{ Name: name, Address: address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{ Name: name, Address: address }
```

### Property Pattern | Multiline

SyntaxKinds: `PropertyPatternClause`

Syntax classes: `PropertyPatternClauseSyntax`

Input

```csharp
{ Name: service.GetClient().GetRepository().GetValue(), Address: address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    Name:
        service
            .GetClient()
            .GetRepository()
            .GetValue(),
    Address: address
}
```

### Property Pattern | Simple Comment

SyntaxKinds: `PropertyPatternClause`

Syntax classes: `PropertyPatternClauseSyntax`

Input

```csharp
{ /* keep */ Name: name, Address: address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    /* keep */ Name: name,
    Address: address
}
```

### Property Pattern | Complex Comment

SyntaxKinds: `PropertyPatternClause`

Syntax classes: `PropertyPatternClauseSyntax`

Input

```csharp
{ Name: name, /* next */ Address: address, Id: id /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
{
    Name: name,
    /* next */ Address: address,
    Id: id
    /* trailing */
}
```

## List Pattern

### List Pattern | Single-line

SyntaxKinds: `ListPattern`

Syntax classes: `ListPatternSyntax`

Input

```csharp
[first, second]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[first, second]
```

### List Pattern | Multiline

SyntaxKinds: `ListPattern`

Syntax classes: `ListPatternSyntax`

Input

```csharp
[firstArgument, secondArgument, thirdArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    firstArgument,
    secondArgument,
    thirdArgument
]
```

### List Pattern | Simple Comment

SyntaxKinds: `ListPattern`

Syntax classes: `ListPatternSyntax`

Input

```csharp
[/* keep */ firstArgument, secondArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    /* keep */ firstArgument,
    secondArgument
]
```

### List Pattern | Complex Comment

SyntaxKinds: `ListPattern`

Syntax classes: `ListPatternSyntax`

Input

```csharp
[firstArgument, /* next */ secondArgument, thirdArgument /* trailing */]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
[
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
]
```

## Pattern Combinator And

### Pattern Combinator And | Single-line

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is > 0 and < 10
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is > 0 and < 10
```

### Pattern Combinator And | Multiline

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is service.GetClient().GetRepository().IsAllowed() and < 10
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is service
    .GetClient()
    .GetRepository()
    .IsAllowed()
and < 10
```

### Pattern Combinator And | Simple Comment

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is /* keep */ > 0 and < 10
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is /* keep */ > 0
and < 10
```

### Pattern Combinator And | Complex Comment

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is > 0 /* next */ and service.GetClient().GetRepository().IsAllowed()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is > 0
/* next */
and service
    .GetClient()
    .GetRepository()
    .IsAllowed()
```

## Pattern Combinator Or

### Pattern Combinator Or | Single-line

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is 1 or 2
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is 1 or 2
```

### Pattern Combinator Or | Multiline

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is 1 or service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is 1
or service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Pattern Combinator Or | Simple Comment

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is 1 or /* keep */ 2
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is 1
or /* keep */ 2
```

### Pattern Combinator Or | Complex Comment

SyntaxKinds: `BinaryPattern`

Syntax classes: `BinaryPatternSyntax`

Input

```csharp
value is 1 /* next */ or service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is 1
/* next */
or service
    .GetClient()
    .GetRepository()
    .GetValue()
```

## Pattern Combinator Not

### Pattern Combinator Not | Single-line

SyntaxKinds: `UnaryPattern`

Syntax classes: `UnaryPatternSyntax`

Input

```csharp
value is not null
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is not null
```

### Pattern Combinator Not | Multiline

SyntaxKinds: `UnaryPattern`

Syntax classes: `UnaryPatternSyntax`

Input

```csharp
value is not service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is not service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Pattern Combinator Not | Simple Comment

SyntaxKinds: `UnaryPattern`

Syntax classes: `UnaryPatternSyntax`

Input

```csharp
value is not /* keep */ null
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is not /* keep */ null
```

### Pattern Combinator Not | Complex Comment

SyntaxKinds: `UnaryPattern`

Syntax classes: `UnaryPatternSyntax`

Input

```csharp
value is not service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value is not service
    .GetClient()
    /* hop */
    .GetRepository()
    .GetValue()
```

## Switch Expression

### Switch Expression | Single-line

SyntaxKinds: `SwitchExpression`

Syntax classes: `SwitchExpressionSyntax`

Input

```csharp
value switch { 1 => firstValue, _ => fallbackValue }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value switch { 1 => firstValue, _ => fallbackValue }
```

### Switch Expression | Multiline

SyntaxKinds: `SwitchExpression`

Syntax classes: `SwitchExpressionSyntax`

Input

```csharp
value switch { 1 => firstValue, 2 => secondValue, _ => fallbackValue }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value switch
{
    1 => firstValue,
    2 => secondValue,
    _ => fallbackValue
}
```

### Switch Expression | Simple Comment

SyntaxKinds: `SwitchExpression`

Syntax classes: `SwitchExpressionSyntax`

Input

```csharp
value switch { /* keep */ 1 => firstValue, _ => fallbackValue }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value switch
{
    /* keep */ 1 => firstValue,
    _ => fallbackValue
}
```

### Switch Expression | Complex Comment

SyntaxKinds: `SwitchExpression`

Syntax classes: `SwitchExpressionSyntax`

Input

```csharp
value switch { 1 => firstValue, /* next */ 2 => secondValue, _ => fallbackValue /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value switch
{
    1 => firstValue,
    /* next */ 2 => secondValue,
    _ => fallbackValue
    /* trailing */
}
```

## Switch Arm Body Promotion

### Switch Arm Body Promotion | Single-line

SyntaxKinds: `SwitchExpressionArm`

Syntax classes: `SwitchExpressionArmSyntax`

Input

```csharp
1 => firstValue
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
1 => firstValue
```

### Switch Arm Body Promotion | Multiline

SyntaxKinds: `SwitchExpressionArm`

Syntax classes: `SwitchExpressionArmSyntax`

Input

```csharp
1 => service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
1 =>
    service
        .GetClient()
        .GetRepository()
        .GetValue()
```

### Switch Arm Body Promotion | Simple Comment

SyntaxKinds: `SwitchExpressionArm`

Syntax classes: `SwitchExpressionArmSyntax`

Input

```csharp
1 => /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
1 =>
    /* keep */ service.GetValue()
```

### Switch Arm Body Promotion | Complex Comment

SyntaxKinds: `SwitchExpressionArm`

Syntax classes: `SwitchExpressionArmSyntax`

Input

```csharp
1 => service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
1 =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
```

## Query Expression

### Query Expression | Single-line

SyntaxKinds: `QueryExpression`, `FromClause`, `WhereClause`, `LetClause`, `OrderByClause`, `SelectClause`, `JoinClause`

Syntax classes: `QueryExpressionSyntax`, `FromClauseSyntax`, `WhereClauseSyntax`, `LetClauseSyntax`, `OrderByClauseSyntax`, `SelectClauseSyntax`, `JoinClauseSyntax`

Input

```csharp
from person in people select person.Name
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
from person in people select person.Name
```

### Query Expression | Multiline

SyntaxKinds: `QueryExpression`, `FromClause`, `WhereClause`, `LetClause`, `OrderByClause`, `SelectClause`, `JoinClause`

Syntax classes: `QueryExpressionSyntax`, `FromClauseSyntax`, `WhereClauseSyntax`, `LetClauseSyntax`, `OrderByClauseSyntax`, `SelectClauseSyntax`, `JoinClauseSyntax`

Input

```csharp
from person in people where service.GetClient().GetRepository().IsAllowed(person) select person.Name
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
from person in people
where service
    .GetClient()
    .GetRepository()
    .IsAllowed(person)
select person.Name
```

### Query Expression | Simple Comment

SyntaxKinds: `QueryExpression`, `FromClause`, `WhereClause`, `LetClause`, `OrderByClause`, `SelectClause`, `JoinClause`

Syntax classes: `QueryExpressionSyntax`, `FromClauseSyntax`, `WhereClauseSyntax`, `LetClauseSyntax`, `OrderByClauseSyntax`, `SelectClauseSyntax`, `JoinClauseSyntax`

Input

```csharp
from person in people where /* keep */ IsAllowed(person) select person.Name
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
from person in people
where /* keep */ IsAllowed(person)
select person.Name
```

### Query Expression | Complex Comment

SyntaxKinds: `QueryExpression`, `FromClause`, `WhereClause`, `LetClause`, `OrderByClause`, `SelectClause`, `JoinClause`

Syntax classes: `QueryExpressionSyntax`, `FromClauseSyntax`, `WhereClauseSyntax`, `LetClauseSyntax`, `OrderByClauseSyntax`, `SelectClauseSyntax`, `JoinClauseSyntax`

Input

```csharp
from person in people /* next */ where IsAllowed(person) /* next */ select person.Name
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
from person in people
/* next */
where IsAllowed(person)
/* next */
select person.Name
```

## Method Signature Parameter List

### Method Signature Parameter List | Single-line

SyntaxKinds: `MethodDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `MethodDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string first, string second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(string first, string second)
```

### Method Signature Parameter List | Multiline

SyntaxKinds: `MethodDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `MethodDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Method Signature Parameter List | Simple Comment

SyntaxKinds: `MethodDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `MethodDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(/* keep */ string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    /* keep */ string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Method Signature Parameter List | Complex Comment

SyntaxKinds: `MethodDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `MethodDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string firstArgument, /* next */ string secondArgument, string thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    /* next */ string secondArgument,
    string thirdArgument
    /* trailing */
)
```

## Constructor Signature Parameter List

### Constructor Signature Parameter List | Single-line

SyntaxKinds: `ConstructorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConstructorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
C(string first, string second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C(string first, string second)
```

### Constructor Signature Parameter List | Multiline

SyntaxKinds: `ConstructorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConstructorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
C(string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Constructor Signature Parameter List | Simple Comment

SyntaxKinds: `ConstructorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConstructorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
C(/* keep */ string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C(
    /* keep */ string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Constructor Signature Parameter List | Complex Comment

SyntaxKinds: `ConstructorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConstructorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
C(string firstArgument, /* next */ string secondArgument, string thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C(
    string firstArgument,
    /* next */ string secondArgument,
    string thirdArgument
    /* trailing */
)
```

## Local Function Signature Parameter List

### Local Function Signature Parameter List | Single-line

SyntaxKinds: `LocalFunctionStatement`, `ParameterList`, `Parameter`

Syntax classes: `LocalFunctionStatementSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string first, string second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(string first, string second)
```

### Local Function Signature Parameter List | Multiline

SyntaxKinds: `LocalFunctionStatement`, `ParameterList`, `Parameter`

Syntax classes: `LocalFunctionStatementSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Local Function Signature Parameter List | Simple Comment

SyntaxKinds: `LocalFunctionStatement`, `ParameterList`, `Parameter`

Syntax classes: `LocalFunctionStatementSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(/* keep */ string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    /* keep */ string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Local Function Signature Parameter List | Complex Comment

SyntaxKinds: `LocalFunctionStatement`, `ParameterList`, `Parameter`

Syntax classes: `LocalFunctionStatementSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string GetValue(string firstArgument, /* next */ string secondArgument, string thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    /* next */ string secondArgument,
    string thirdArgument
    /* trailing */
)
```

## Operator Signature Parameter List

### Operator Signature Parameter List | Single-line

SyntaxKinds: `OperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `OperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static C operator +(C first, C second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static C operator +(C first, C second)
```

### Operator Signature Parameter List | Multiline

SyntaxKinds: `OperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `OperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static C operator +(C firstArgument, C secondArgument, C thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static C operator +(
    C firstArgument,
    C secondArgument,
    C thirdArgument
)
```

### Operator Signature Parameter List | Simple Comment

SyntaxKinds: `OperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `OperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static C operator +(/* keep */ C firstArgument, C secondArgument, C thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static C operator +(
    /* keep */ C firstArgument,
    C secondArgument,
    C thirdArgument
)
```

### Operator Signature Parameter List | Complex Comment

SyntaxKinds: `OperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `OperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static C operator +(C firstArgument, /* next */ C secondArgument, C thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static C operator +(
    C firstArgument,
    /* next */ C secondArgument,
    C thirdArgument
    /* trailing */
)
```

## Conversion Signature Parameter List

### Conversion Signature Parameter List | Single-line

SyntaxKinds: `ConversionOperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConversionOperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static implicit operator string(C value)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static implicit operator string(C value)
```

### Conversion Signature Parameter List | Multiline

SyntaxKinds: `ConversionOperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConversionOperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static implicit operator string(C firstArgument, C secondArgument, C thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static implicit operator string(
    C firstArgument,
    C secondArgument,
    C thirdArgument
)
```

### Conversion Signature Parameter List | Simple Comment

SyntaxKinds: `ConversionOperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConversionOperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static implicit operator string(/* keep */ C firstArgument, C secondArgument, C thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static implicit operator string(
    /* keep */ C firstArgument,
    C secondArgument,
    C thirdArgument
)
```

### Conversion Signature Parameter List | Complex Comment

SyntaxKinds: `ConversionOperatorDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `ConversionOperatorDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
static implicit operator string(C firstArgument, /* next */ C secondArgument, C thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static implicit operator string(
    C firstArgument,
    /* next */ C secondArgument,
    C thirdArgument
    /* trailing */
)
```

## Property Declaration Signature Context

### Property Declaration Signature Context | Single-line

SyntaxKinds: `PropertyDeclaration` with attached suffix structures

Syntax classes: `PropertyDeclarationSyntax`

Input

```csharp
string Value { get; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value { get; }
```

### Property Declaration Signature Context | Multiline

SyntaxKinds: `PropertyDeclaration` with attached suffix structures

Syntax classes: `PropertyDeclarationSyntax`

Input

```csharp
string Value { get; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value { get; }
```

Note: plain property declarations have no multiline parameter-like suffix of their own unless another supported family triggers.

### Property Declaration Signature Context | Simple Comment

SyntaxKinds: `PropertyDeclaration` with attached suffix structures

Syntax classes: `PropertyDeclarationSyntax`

Input

```csharp
string Value /* keep */ { get; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value /* keep */ { get; }
```

### Property Declaration Signature Context | Complex Comment

SyntaxKinds: `PropertyDeclaration` with attached suffix structures

Syntax classes: `PropertyDeclarationSyntax`

Input

```csharp
/* before */ string Value { get; } /* after */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
/* before */ string Value { get; } /* after */
```

## Indexer Signature Parameter List

### Indexer Signature Parameter List | Single-line

SyntaxKinds: `IndexerDeclaration`, `BracketedParameterList`, `Parameter`

Syntax classes: `IndexerDeclarationSyntax`, `BracketedParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string this[int index, string name]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[int index, string name]
```

### Indexer Signature Parameter List | Multiline

SyntaxKinds: `IndexerDeclaration`, `BracketedParameterList`, `Parameter`

Syntax classes: `IndexerDeclarationSyntax`, `BracketedParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string this[int firstArgument, string secondArgument, string thirdArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[
    int firstArgument,
    string secondArgument,
    string thirdArgument
]
```

### Indexer Signature Parameter List | Simple Comment

SyntaxKinds: `IndexerDeclaration`, `BracketedParameterList`, `Parameter`

Syntax classes: `IndexerDeclarationSyntax`, `BracketedParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string this[/* keep */ int firstArgument, string secondArgument, string thirdArgument]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[
    /* keep */ int firstArgument,
    string secondArgument,
    string thirdArgument
]
```

### Indexer Signature Parameter List | Complex Comment

SyntaxKinds: `IndexerDeclaration`, `BracketedParameterList`, `Parameter`

Syntax classes: `IndexerDeclarationSyntax`, `BracketedParameterListSyntax`, `ParameterSyntax`

Input

```csharp
string this[int firstArgument, /* next */ string secondArgument, string thirdArgument /* trailing */]
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[
    int firstArgument,
    /* next */ string secondArgument,
    string thirdArgument
    /* trailing */
]
```

## Delegate Signature Parameter List

### Delegate Signature Parameter List | Single-line

SyntaxKinds: `DelegateDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `DelegateDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
delegate string ValueProvider(string first, string second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate string ValueProvider(string first, string second)
```

### Delegate Signature Parameter List | Multiline

SyntaxKinds: `DelegateDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `DelegateDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
delegate string ValueProvider(string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate string ValueProvider(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Delegate Signature Parameter List | Simple Comment

SyntaxKinds: `DelegateDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `DelegateDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
delegate string ValueProvider(/* keep */ string firstArgument, string secondArgument, string thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate string ValueProvider(
    /* keep */ string firstArgument,
    string secondArgument,
    string thirdArgument
)
```

### Delegate Signature Parameter List | Complex Comment

SyntaxKinds: `DelegateDeclaration`, `ParameterList`, `Parameter`

Syntax classes: `DelegateDeclarationSyntax`, `ParameterListSyntax`, `ParameterSyntax`

Input

```csharp
delegate string ValueProvider(string firstArgument, /* next */ string secondArgument, string thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate string ValueProvider(
    string firstArgument,
    /* next */ string secondArgument,
    string thirdArgument
    /* trailing */
)
```

## Primary Constructor Parameter List

### Primary Constructor Parameter List | Single-line

SyntaxKinds: type declaration with primary constructor `ParameterList`

Syntax classes: `RecordDeclarationSyntax`, `ClassDeclarationSyntax`, `StructDeclarationSyntax`, `ParameterListSyntax`

Input

```csharp
record Person(string Name, int Age)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
record Person(string Name, int Age)
```

### Primary Constructor Parameter List | Multiline

SyntaxKinds: type declaration with primary constructor `ParameterList`

Syntax classes: `RecordDeclarationSyntax`, `ClassDeclarationSyntax`, `StructDeclarationSyntax`, `ParameterListSyntax`

Input

```csharp
record Person(string FirstArgument, string SecondArgument, string ThirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
record Person(
    string FirstArgument,
    string SecondArgument,
    string ThirdArgument
)
```

### Primary Constructor Parameter List | Simple Comment

SyntaxKinds: type declaration with primary constructor `ParameterList`

Syntax classes: `RecordDeclarationSyntax`, `ClassDeclarationSyntax`, `StructDeclarationSyntax`, `ParameterListSyntax`

Input

```csharp
record Person(/* keep */ string FirstArgument, string SecondArgument, string ThirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
record Person(
    /* keep */ string FirstArgument,
    string SecondArgument,
    string ThirdArgument
)
```

### Primary Constructor Parameter List | Complex Comment

SyntaxKinds: type declaration with primary constructor `ParameterList`

Syntax classes: `RecordDeclarationSyntax`, `ClassDeclarationSyntax`, `StructDeclarationSyntax`, `ParameterListSyntax`

Input

```csharp
record Person(string FirstArgument, /* next */ string SecondArgument, string ThirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
record Person(
    string FirstArgument,
    /* next */ string SecondArgument,
    string ThirdArgument
    /* trailing */
)
```

## Base List

### Base List | Single-line

SyntaxKinds: `BaseList`, `SimpleBaseType`

Syntax classes: `BaseListSyntax`, `SimpleBaseTypeSyntax`

Input

```csharp
class C : BaseType
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class C : BaseType
```

### Base List | Multiline

SyntaxKinds: `BaseList`, `SimpleBaseType`

Syntax classes: `BaseListSyntax`, `SimpleBaseTypeSyntax`

Input

```csharp
class C : BaseType, IFirstInterface, ISecondInterface
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class C
    : BaseType,
    IFirstInterface,
    ISecondInterface
```

### Base List | Simple Comment

SyntaxKinds: `BaseList`, `SimpleBaseType`

Syntax classes: `BaseListSyntax`, `SimpleBaseTypeSyntax`

Input

```csharp
class C : /* keep */ BaseType, IFirstInterface, ISecondInterface
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class C
    : /* keep */ BaseType,
    IFirstInterface,
    ISecondInterface
```

### Base List | Complex Comment

SyntaxKinds: `BaseList`, `SimpleBaseType`

Syntax classes: `BaseListSyntax`, `SimpleBaseTypeSyntax`

Input

```csharp
class C : BaseType, /* next */ IFirstInterface, ISecondInterface /* trailing */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class C
    : BaseType,
    /* next */ IFirstInterface,
    ISecondInterface
    /* trailing */
```

## Type Declaration Generic Parameter List

### Type Declaration Generic Parameter List | Single-line

SyntaxKinds: `TypeParameterList`, `TypeParameter`, type declaration header

Syntax classes: `TypeParameterListSyntax`, `TypeParameterSyntax`, `ClassDeclarationSyntax`

Input

```csharp
class ValueProvider<TSource, TResult>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class ValueProvider<TSource, TResult>
```

### Type Declaration Generic Parameter List | Multiline

SyntaxKinds: `TypeParameterList`, `TypeParameter`, type declaration header

Syntax classes: `TypeParameterListSyntax`, `TypeParameterSyntax`, `ClassDeclarationSyntax`

Input

```csharp
class ValueProvider<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class ValueProvider<
    VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>
```

### Type Declaration Generic Parameter List | Simple Comment

SyntaxKinds: `TypeParameterList`, `TypeParameter`, type declaration header

Syntax classes: `TypeParameterListSyntax`, `TypeParameterSyntax`, `ClassDeclarationSyntax`

Input

```csharp
class ValueProvider</* keep */ VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class ValueProvider<
    /* keep */ VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>
```

### Type Declaration Generic Parameter List | Complex Comment

SyntaxKinds: `TypeParameterList`, `TypeParameter`, type declaration header

Syntax classes: `TypeParameterListSyntax`, `TypeParameterSyntax`, `ClassDeclarationSyntax`

Input

```csharp
class ValueProvider<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
class ValueProvider<
    VeryLongTypeNameOne,
    /* next */ VeryLongTypeNameTwo,
    VeryLongTypeNameThree
    /* trailing */
>
```

## Generic Type-Argument Fallback Block

### Generic Type-Argument Fallback Block | Single-line

SyntaxKinds: `TypeArgumentList`, `GenericName`

Syntax classes: `TypeArgumentListSyntax`, `GenericNameSyntax`

Input

```csharp
ValueProvider<ShortOne, ShortTwo>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ValueProvider<ShortOne, ShortTwo>
```

### Generic Type-Argument Fallback Block | Multiline

SyntaxKinds: `TypeArgumentList`, `GenericName`

Syntax classes: `TypeArgumentListSyntax`, `GenericNameSyntax`

Input

```csharp
ValueProvider<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ValueProvider<
    VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>
```

### Generic Type-Argument Fallback Block | Simple Comment

SyntaxKinds: `TypeArgumentList`, `GenericName`

Syntax classes: `TypeArgumentListSyntax`, `GenericNameSyntax`

Input

```csharp
ValueProvider</* keep */ VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ValueProvider<
    /* keep */ VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>
```

### Generic Type-Argument Fallback Block | Complex Comment

SyntaxKinds: `TypeArgumentList`, `GenericName`

Syntax classes: `TypeArgumentListSyntax`, `GenericNameSyntax`

Input

```csharp
ValueProvider<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
ValueProvider<
    VeryLongTypeNameOne,
    /* next */ VeryLongTypeNameTwo,
    VeryLongTypeNameThree
    /* trailing */
>
```

## Where Clause

### Where Clause | Single-line

SyntaxKinds: `TypeParameterConstraintClause`

Syntax classes: `TypeParameterConstraintClauseSyntax`

Input

```csharp
where T : class
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
where T : class
```

### Where Clause | Multiline

SyntaxKinds: `TypeParameterConstraintClause`

Syntax classes: `TypeParameterConstraintClauseSyntax`

Input

```csharp
where TResult : BaseType, IFirstVeryLongInterface, ISecondVeryLongInterface, new()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
where TResult
    : BaseType,
    IFirstVeryLongInterface,
    ISecondVeryLongInterface,
    new()
```

### Where Clause | Simple Comment

SyntaxKinds: `TypeParameterConstraintClause`

Syntax classes: `TypeParameterConstraintClauseSyntax`

Input

```csharp
where T : /* keep */ BaseType, IDisposable
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
where T
    : /* keep */ BaseType,
    IDisposable
```

### Where Clause | Complex Comment

SyntaxKinds: `TypeParameterConstraintClause`

Syntax classes: `TypeParameterConstraintClauseSyntax`

Input

```csharp
where T : BaseType, /* next */ IDisposable, IAsyncDisposable /* trailing */
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
where T
    : BaseType,
    /* next */ IDisposable,
    IAsyncDisposable
    /* trailing */
```

## Expression-Bodied Method

### Expression-Bodied Method | Single-line

SyntaxKinds: `MethodDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue() => value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() => value;
```

### Expression-Bodied Method | Multiline

SyntaxKinds: `MethodDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue() => service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() =>
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Expression-Bodied Method | Simple Comment

SyntaxKinds: `MethodDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue() => /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() =>
    /* keep */ service.GetValue();
```

### Expression-Bodied Method | Complex Comment

SyntaxKinds: `MethodDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue() => service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Expression-Bodied Property

### Expression-Bodied Property | Single-line

SyntaxKinds: `PropertyDeclaration`, `ArrowExpressionClause`

Syntax classes: `PropertyDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string Value => value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value => value;
```

### Expression-Bodied Property | Multiline

SyntaxKinds: `PropertyDeclaration`, `ArrowExpressionClause`

Syntax classes: `PropertyDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string Value => service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value =>
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Expression-Bodied Property | Simple Comment

SyntaxKinds: `PropertyDeclaration`, `ArrowExpressionClause`

Syntax classes: `PropertyDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string Value => /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value =>
    /* keep */ service.GetValue();
```

### Expression-Bodied Property | Complex Comment

SyntaxKinds: `PropertyDeclaration`, `ArrowExpressionClause`

Syntax classes: `PropertyDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string Value => service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string Value =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Expression-Bodied Indexer

### Expression-Bodied Indexer | Single-line

SyntaxKinds: `IndexerDeclaration`, `ArrowExpressionClause`

Syntax classes: `IndexerDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string this[int index] => values[index];
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[int index] => values[index];
```

### Expression-Bodied Indexer | Multiline

SyntaxKinds: `IndexerDeclaration`, `ArrowExpressionClause`

Syntax classes: `IndexerDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string this[int index] => service.GetClient().GetRepository().GetValue(index);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[int index] =>
    service
        .GetClient()
        .GetRepository()
        .GetValue(index);
```

### Expression-Bodied Indexer | Simple Comment

SyntaxKinds: `IndexerDeclaration`, `ArrowExpressionClause`

Syntax classes: `IndexerDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string this[int index] => /* keep */ service.GetValue(index);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[int index] =>
    /* keep */ service.GetValue(index);
```

### Expression-Bodied Indexer | Complex Comment

SyntaxKinds: `IndexerDeclaration`, `ArrowExpressionClause`

Syntax classes: `IndexerDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string this[int index] => service.GetClient() /* hop */ .GetRepository().GetValue(index);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string this[int index] =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue(index);
```

## Expression-Bodied Operator Or Conversion

### Expression-Bodied Operator Or Conversion | Single-line

SyntaxKinds: `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
static string operator +(C left, C right) => value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right) => value;
```

### Expression-Bodied Operator Or Conversion | Multiline

SyntaxKinds: `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
static string operator +(C left, C right) => service.GetClient().GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right) =>
    service
        .GetClient()
        .GetRepository()
        .GetValue();
```

### Expression-Bodied Operator Or Conversion | Simple Comment

SyntaxKinds: `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
static string operator +(C left, C right) => /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right) =>
    /* keep */ service.GetValue();
```

### Expression-Bodied Operator Or Conversion | Complex Comment

SyntaxKinds: `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
static string operator +(C left, C right) => service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right) =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Lambda Expression

### Lambda Expression | Single-line

SyntaxKinds: `SimpleLambdaExpression`, `ParenthesizedLambdaExpression`, `ArrowExpressionClause`

Syntax classes: `SimpleLambdaExpressionSyntax`, `ParenthesizedLambdaExpressionSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
value => value.Name
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value => value.Name
```

### Lambda Expression | Multiline

SyntaxKinds: `SimpleLambdaExpression`, `ParenthesizedLambdaExpression`, `ArrowExpressionClause`

Syntax classes: `SimpleLambdaExpressionSyntax`, `ParenthesizedLambdaExpressionSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
value => value.Service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value =>
    value
        .Service
        .GetClient()
        .GetRepository()
        .GetValue()
```

### Lambda Expression | Simple Comment

SyntaxKinds: `SimpleLambdaExpression`, `ParenthesizedLambdaExpression`, `ArrowExpressionClause`

Syntax classes: `SimpleLambdaExpressionSyntax`, `ParenthesizedLambdaExpressionSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
value => /* keep */ value.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
value =>
    /* keep */ value.GetValue()
```

### Lambda Expression | Complex Comment

SyntaxKinds: `SimpleLambdaExpression`, `ParenthesizedLambdaExpression`, `ArrowExpressionClause`

Syntax classes: `SimpleLambdaExpressionSyntax`, `ParenthesizedLambdaExpressionSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
(firstArgument, /* next */ secondArgument, thirdArgument /* trailing */) => firstArgument
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
)
=>
    firstArgument
```

## Anonymous Method

### Anonymous Method | Single-line

SyntaxKinds: `AnonymousMethodExpression`, `Block`

Syntax classes: `AnonymousMethodExpressionSyntax`, `BlockSyntax`

Input

```csharp
delegate () { return value; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate () { return value; }
```

### Anonymous Method | Multiline

SyntaxKinds: `AnonymousMethodExpression`, `Block`

Syntax classes: `AnonymousMethodExpressionSyntax`, `BlockSyntax`

Input

```csharp
delegate () { return service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate ()
{
    return
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Anonymous Method | Simple Comment

SyntaxKinds: `AnonymousMethodExpression`, `Block`

Syntax classes: `AnonymousMethodExpressionSyntax`, `BlockSyntax`

Input

```csharp
delegate () { return /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate ()
{
    return
        /* keep */ service.GetValue();
}
```

### Anonymous Method | Complex Comment

SyntaxKinds: `AnonymousMethodExpression`, `Block`

Syntax classes: `AnonymousMethodExpressionSyntax`, `BlockSyntax`

Input

```csharp
delegate () { return service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
delegate ()
{
    return
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## If Header Block

### If Header Block | Single-line

SyntaxKinds: `IfStatement`

Syntax classes: `IfStatementSyntax`

Input

```csharp
if (condition)
    return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (condition)
    return;
```

### If Header Block | Multiline

SyntaxKinds: `IfStatement`

Syntax classes: `IfStatementSyntax`

Input

```csharp
if (service.GetClient().GetRepository().IsReady)
    return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (
    service
        .GetClient()
        .GetRepository()
        .IsReady
)
    return;
```

### If Header Block | Simple Comment

SyntaxKinds: `IfStatement`

Syntax classes: `IfStatementSyntax`

Input

```csharp
if (/* keep */ condition)
    return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (
    /* keep */ condition
)
    return;
```

### If Header Block | Complex Comment

SyntaxKinds: `IfStatement`

Syntax classes: `IfStatementSyntax`

Input

```csharp
if (service.GetClient() /* hop */ .GetRepository().IsReady)
    return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .IsReady
)
    return;
```

## While Header Block

### While Header Block | Single-line

SyntaxKinds: `WhileStatement`

Syntax classes: `WhileStatementSyntax`

Input

```csharp
while (condition)
    DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
while (condition)
    DoWork();
```

### While Header Block | Multiline

SyntaxKinds: `WhileStatement`

Syntax classes: `WhileStatementSyntax`

Input

```csharp
while (service.GetClient().GetRepository().IsReady)
    DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
while (
    service
        .GetClient()
        .GetRepository()
        .IsReady
)
    DoWork();
```

### While Header Block | Simple Comment

SyntaxKinds: `WhileStatement`

Syntax classes: `WhileStatementSyntax`

Input

```csharp
while (/* keep */ condition)
    DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
while (
    /* keep */ condition
)
    DoWork();
```

### While Header Block | Complex Comment

SyntaxKinds: `WhileStatement`

Syntax classes: `WhileStatementSyntax`

Input

```csharp
while (service.GetClient() /* hop */ .GetRepository().IsReady)
    DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
while (
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .IsReady
)
    DoWork();
```

## Do While Header Block

### Do While Header Block | Single-line

SyntaxKinds: `DoStatement`

Syntax classes: `DoStatementSyntax`

Input

```csharp
do DoWork(); while (condition);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
do DoWork(); while (condition);
```

### Do While Header Block | Multiline

SyntaxKinds: `DoStatement`

Syntax classes: `DoStatementSyntax`

Input

```csharp
do DoWork(); while (service.GetClient().GetRepository().IsReady);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
do DoWork(); while (
    service
        .GetClient()
        .GetRepository()
        .IsReady
);
```

### Do While Header Block | Simple Comment

SyntaxKinds: `DoStatement`

Syntax classes: `DoStatementSyntax`

Input

```csharp
do DoWork(); while (/* keep */ condition);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
do DoWork(); while (
    /* keep */ condition
);
```

### Do While Header Block | Complex Comment

SyntaxKinds: `DoStatement`

Syntax classes: `DoStatementSyntax`

Input

```csharp
do DoWork(); while (service.GetClient() /* hop */ .GetRepository().IsReady);
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
do DoWork(); while (
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .IsReady
);
```

## For Header Block

### For Header Block | Single-line

SyntaxKinds: `ForStatement`

Syntax classes: `ForStatementSyntax`

Input

```csharp
for (var i = 0; i < 10; i++) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
for (var i = 0; i < 10; i++) DoWork();
```

### For Header Block | Multiline

SyntaxKinds: `ForStatement`

Syntax classes: `ForStatementSyntax`

Input

```csharp
for (var i = 0, j = 1, k = 2; service.GetClient().GetRepository().IsReady; iterator()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
for (
    var i = 0, j = 1, k = 2;
    service
        .GetClient()
        .GetRepository()
        .IsReady;
    iterator()
)
    DoWork();
```

### For Header Block | Simple Comment

SyntaxKinds: `ForStatement`

Syntax classes: `ForStatementSyntax`

Input

```csharp
for (var i = 0; /* keep */ condition; iterator()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
for (
    var i = 0;
    /* keep */ condition;
    iterator()
)
    DoWork();
```

### For Header Block | Complex Comment

SyntaxKinds: `ForStatement`

Syntax classes: `ForStatementSyntax`

Input

```csharp
for (var i = 0, /* next */ j = 1, k = 2 /* trailing */; condition; iterator()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
for (
    var i = 0,
    /* next */ j = 1,
    k = 2
    /* trailing */;
    condition;
    iterator()
)
    DoWork();
```

## Foreach Header Block

### Foreach Header Block | Single-line

SyntaxKinds: `ForEachStatement`, `ForEachVariableStatement`

Syntax classes: `ForEachStatementSyntax`, `ForEachVariableStatementSyntax`

Input

```csharp
foreach (var item in items) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
foreach (var item in items) DoWork();
```

### Foreach Header Block | Multiline

SyntaxKinds: `ForEachStatement`, `ForEachVariableStatement`

Syntax classes: `ForEachStatementSyntax`, `ForEachVariableStatementSyntax`

Input

```csharp
foreach (var item in service.GetClient().GetRepository().GetItems()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
foreach (
    var item in service
        .GetClient()
        .GetRepository()
        .GetItems()
)
    DoWork();
```

### Foreach Header Block | Simple Comment

SyntaxKinds: `ForEachStatement`, `ForEachVariableStatement`

Syntax classes: `ForEachStatementSyntax`, `ForEachVariableStatementSyntax`

Input

```csharp
foreach (/* keep */ var item in items) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
foreach (
    /* keep */ var item in items
)
    DoWork();
```

### Foreach Header Block | Complex Comment

SyntaxKinds: `ForEachStatement`, `ForEachVariableStatement`

Syntax classes: `ForEachStatementSyntax`, `ForEachVariableStatementSyntax`

Input

```csharp
foreach (var item in service.GetClient() /* hop */ .GetRepository().GetItems()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
foreach (
    var item in service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetItems()
)
    DoWork();
```

## Switch Statement Header Block

### Switch Statement Header Block | Single-line

SyntaxKinds: `SwitchStatement`

Syntax classes: `SwitchStatementSyntax`

Input

```csharp
switch (value) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
switch (value) { }
```

### Switch Statement Header Block | Multiline

SyntaxKinds: `SwitchStatement`

Syntax classes: `SwitchStatementSyntax`

Input

```csharp
switch (service.GetClient().GetRepository().GetValue()) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
switch (
    service
        .GetClient()
        .GetRepository()
        .GetValue()
) { }
```

### Switch Statement Header Block | Simple Comment

SyntaxKinds: `SwitchStatement`

Syntax classes: `SwitchStatementSyntax`

Input

```csharp
switch (/* keep */ value) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
switch (
    /* keep */ value
) { }
```

### Switch Statement Header Block | Complex Comment

SyntaxKinds: `SwitchStatement`

Syntax classes: `SwitchStatementSyntax`

Input

```csharp
switch (service.GetClient() /* hop */ .GetRepository().GetValue()) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
switch (
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
) { }
```

## Lock Header Block

### Lock Header Block | Single-line

SyntaxKinds: `LockStatement`

Syntax classes: `LockStatementSyntax`

Input

```csharp
lock (syncRoot) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
lock (syncRoot) DoWork();
```

### Lock Header Block | Multiline

SyntaxKinds: `LockStatement`

Syntax classes: `LockStatementSyntax`

Input

```csharp
lock (service.GetClient().GetRepository().SyncRoot) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
lock (
    service
        .GetClient()
        .GetRepository()
        .SyncRoot
)
    DoWork();
```

### Lock Header Block | Simple Comment

SyntaxKinds: `LockStatement`

Syntax classes: `LockStatementSyntax`

Input

```csharp
lock (/* keep */ syncRoot) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
lock (
    /* keep */ syncRoot
)
    DoWork();
```

### Lock Header Block | Complex Comment

SyntaxKinds: `LockStatement`

Syntax classes: `LockStatementSyntax`

Input

```csharp
lock (service.GetClient() /* hop */ .GetRepository().SyncRoot) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
lock (
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .SyncRoot
)
    DoWork();
```

## Using Header Block

### Using Header Block | Single-line

SyntaxKinds: `UsingStatement`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
using (var value = Create()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
using (var value = Create()) DoWork();
```

### Using Header Block | Multiline

SyntaxKinds: `UsingStatement`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
using (var value = service.GetClient().GetRepository().Create()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
using (
    var value =
        service
            .GetClient()
            .GetRepository()
            .Create()
)
    DoWork();
```

### Using Header Block | Simple Comment

SyntaxKinds: `UsingStatement`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
using (/* keep */ var value = Create()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
using (
    /* keep */ var value = Create()
)
    DoWork();
```

### Using Header Block | Complex Comment

SyntaxKinds: `UsingStatement`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
using (var value = service.GetClient() /* hop */ .GetRepository().Create()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
using (
    var value =
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .Create()
)
    DoWork();
```

## Await Using Header Block

### Await Using Header Block | Single-line

SyntaxKinds: `UsingStatement` with `await`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
await using var value = CreateAsync();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await using var value = CreateAsync();
```

### Await Using Header Block | Multiline

SyntaxKinds: `UsingStatement` with `await`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
await using var value = service.GetClient().GetRepository().CreateAsync();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await using var value =
    service
        .GetClient()
        .GetRepository()
        .CreateAsync();
```

### Await Using Header Block | Simple Comment

SyntaxKinds: `UsingStatement` with `await`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
await using var value = /* keep */ CreateAsync();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await using var value =
    /* keep */ CreateAsync();
```

### Await Using Header Block | Complex Comment

SyntaxKinds: `UsingStatement` with `await`

Syntax classes: `UsingStatementSyntax`

Input

```csharp
await using var value = service.GetClient() /* hop */ .GetRepository().CreateAsync();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
await using var value =
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .CreateAsync();
```

## Fixed Header Block

### Fixed Header Block | Single-line

SyntaxKinds: `FixedStatement`

Syntax classes: `FixedStatementSyntax`

Input

```csharp
fixed (int* pointer = values) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
fixed (int* pointer = values) DoWork();
```

### Fixed Header Block | Multiline

SyntaxKinds: `FixedStatement`

Syntax classes: `FixedStatementSyntax`

Input

```csharp
fixed (int* pointer = service.GetClient().GetRepository().GetValues()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
fixed (
    int* pointer =
        service
            .GetClient()
            .GetRepository()
            .GetValues()
)
    DoWork();
```

### Fixed Header Block | Simple Comment

SyntaxKinds: `FixedStatement`

Syntax classes: `FixedStatementSyntax`

Input

```csharp
fixed (/* keep */ int* pointer = values) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
fixed (
    /* keep */ int* pointer = values
)
    DoWork();
```

### Fixed Header Block | Complex Comment

SyntaxKinds: `FixedStatement`

Syntax classes: `FixedStatementSyntax`

Input

```csharp
fixed (int* pointer = service.GetClient() /* hop */ .GetRepository().GetValues()) DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
fixed (
    int* pointer =
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValues()
)
    DoWork();
```

## Checked Block

### Checked Block | Single-line

SyntaxKinds: `CheckedStatement`

Syntax classes: `CheckedStatementSyntax`

Input

```csharp
checked { value = other; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
checked { value = other; }
```

### Checked Block | Multiline

SyntaxKinds: `CheckedStatement`

Syntax classes: `CheckedStatementSyntax`

Input

```csharp
checked { value = service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
checked { value =
    service
        .GetClient()
        .GetRepository()
        .GetValue(); }
```

### Checked Block | Simple Comment

SyntaxKinds: `CheckedStatement`

Syntax classes: `CheckedStatementSyntax`

Input

```csharp
checked { value = /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
checked { value =
    /* keep */ service.GetValue(); }
```

### Checked Block | Complex Comment

SyntaxKinds: `CheckedStatement`

Syntax classes: `CheckedStatementSyntax`

Input

```csharp
checked { value = service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
checked { value =
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue(); }
```

## Unchecked Block

### Unchecked Block | Single-line

SyntaxKinds: `UncheckedStatement`

Syntax classes: `UncheckedStatementSyntax`

Input

```csharp
unchecked { value = other; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
unchecked { value = other; }
```

### Unchecked Block | Multiline

SyntaxKinds: `UncheckedStatement`

Syntax classes: `UncheckedStatementSyntax`

Input

```csharp
unchecked { value = service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
unchecked { value =
    service
        .GetClient()
        .GetRepository()
        .GetValue(); }
```

### Unchecked Block | Simple Comment

SyntaxKinds: `UncheckedStatement`

Syntax classes: `UncheckedStatementSyntax`

Input

```csharp
unchecked { value = /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
unchecked { value =
    /* keep */ service.GetValue(); }
```

### Unchecked Block | Complex Comment

SyntaxKinds: `UncheckedStatement`

Syntax classes: `UncheckedStatementSyntax`

Input

```csharp
unchecked { value = service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
unchecked { value =
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue(); }
```

## Catch When Continuation

### Catch When Continuation | Single-line

SyntaxKinds: `CatchClause`, `CatchDeclaration`, `CatchFilterClause`

Syntax classes: `CatchClauseSyntax`, `CatchDeclarationSyntax`, `CatchFilterClauseSyntax`

Input

```csharp
catch (Exception ex) when (ShouldHandle(ex)) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
catch (Exception ex) when (ShouldHandle(ex)) { }
```

### Catch When Continuation | Multiline

SyntaxKinds: `CatchClause`, `CatchDeclaration`, `CatchFilterClause`

Syntax classes: `CatchClauseSyntax`, `CatchDeclarationSyntax`, `CatchFilterClauseSyntax`

Input

```csharp
catch (Exception ex) when (service.GetClient().GetRepository().ShouldHandle(ex)) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
catch (Exception ex)
    when (
        service
            .GetClient()
            .GetRepository()
            .ShouldHandle(ex)
    ) { }
```

### Catch When Continuation | Simple Comment

SyntaxKinds: `CatchClause`, `CatchDeclaration`, `CatchFilterClause`

Syntax classes: `CatchClauseSyntax`, `CatchDeclarationSyntax`, `CatchFilterClauseSyntax`

Input

```csharp
catch (Exception ex) when (/* keep */ ShouldHandle(ex)) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
catch (Exception ex)
    when (
        /* keep */ ShouldHandle(ex)
    ) { }
```

### Catch When Continuation | Complex Comment

SyntaxKinds: `CatchClause`, `CatchDeclaration`, `CatchFilterClause`

Syntax classes: `CatchClauseSyntax`, `CatchDeclarationSyntax`, `CatchFilterClauseSyntax`

Input

```csharp
catch (Exception ex) when (service.GetClient() /* hop */ .GetRepository().ShouldHandle(ex)) { }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
catch (Exception ex)
    when (
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .ShouldHandle(ex)
    ) { }
```

## Case When Guarded Label

### Case When Guarded Label | Single-line

SyntaxKinds: `CasePatternSwitchLabel`, `CaseSwitchLabel`, `WhenClause`, `SwitchSection`

Syntax classes: `CasePatternSwitchLabelSyntax`, `CaseSwitchLabelSyntax`, `WhenClauseSyntax`, `SwitchSectionSyntax`

Input

```csharp
case 1 when ShouldHandle(value):
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
case 1 when ShouldHandle(value):
```

### Case When Guarded Label | Multiline

SyntaxKinds: `CasePatternSwitchLabel`, `CaseSwitchLabel`, `WhenClause`, `SwitchSection`

Syntax classes: `CasePatternSwitchLabelSyntax`, `CaseSwitchLabelSyntax`, `WhenClauseSyntax`, `SwitchSectionSyntax`

Input

```csharp
case 1 when service.GetClient().GetRepository().ShouldHandle(value):
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
case 1
    when
        service
            .GetClient()
            .GetRepository()
            .ShouldHandle(value):
```

### Case When Guarded Label | Simple Comment

SyntaxKinds: `CasePatternSwitchLabel`, `CaseSwitchLabel`, `WhenClause`, `SwitchSection`

Syntax classes: `CasePatternSwitchLabelSyntax`, `CaseSwitchLabelSyntax`, `WhenClauseSyntax`, `SwitchSectionSyntax`

Input

```csharp
case 1 when /* keep */ ShouldHandle(value):
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
case 1
    when
        /* keep */ ShouldHandle(value):
```

### Case When Guarded Label | Complex Comment

SyntaxKinds: `CasePatternSwitchLabel`, `CaseSwitchLabel`, `WhenClause`, `SwitchSection`

Syntax classes: `CasePatternSwitchLabelSyntax`, `CaseSwitchLabelSyntax`, `WhenClauseSyntax`, `SwitchSectionSyntax`

Input

```csharp
case 1 when service.GetClient() /* hop */ .GetRepository().ShouldHandle(value):
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
case 1
    when
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .ShouldHandle(value):
```

## Same-Line Header Plus Embedded Statement Split

### Same-Line Header Plus Embedded Statement Split | Single-line

SyntaxKinds: header statements with embedded `StatementSyntax`

Syntax classes: `IfStatementSyntax`, `WhileStatementSyntax`, `ForStatementSyntax`, `ForEachStatementSyntax`, `LockStatementSyntax`, `UsingStatementSyntax`, `FixedStatementSyntax`, `CheckedStatementSyntax`, `UncheckedStatementSyntax`

Input

```csharp
if (condition)
    return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (condition)
    return;
```

### Same-Line Header Plus Embedded Statement Split | Multiline

SyntaxKinds: header statements with embedded `StatementSyntax`

Syntax classes: `IfStatementSyntax`, `WhileStatementSyntax`, `ForStatementSyntax`, `ForEachStatementSyntax`, `LockStatementSyntax`, `UsingStatementSyntax`, `FixedStatementSyntax`, `CheckedStatementSyntax`, `UncheckedStatementSyntax`

Input

```csharp
if (condition) return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (condition)
    return;
```

### Same-Line Header Plus Embedded Statement Split | Simple Comment

SyntaxKinds: header statements with embedded `StatementSyntax`

Syntax classes: `IfStatementSyntax`, `WhileStatementSyntax`, `ForStatementSyntax`, `ForEachStatementSyntax`, `LockStatementSyntax`, `UsingStatementSyntax`, `FixedStatementSyntax`, `CheckedStatementSyntax`, `UncheckedStatementSyntax`

Input

```csharp
if (condition) /* keep */ return;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (condition)
    /* keep */ return;
```

### Same-Line Header Plus Embedded Statement Split | Complex Comment

SyntaxKinds: header statements with embedded `StatementSyntax`

Syntax classes: `IfStatementSyntax`, `WhileStatementSyntax`, `ForStatementSyntax`, `ForEachStatementSyntax`, `LockStatementSyntax`, `UsingStatementSyntax`, `FixedStatementSyntax`, `CheckedStatementSyntax`, `UncheckedStatementSyntax`

Input

```csharp
if (condition) /* keep */ DoWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
if (condition)
    /* keep */ DoWork();
```

## Same-Scope Same-Line Statement Split

### Same-Scope Same-Line Statement Split | Single-line

SyntaxKinds: contained statements in a common `Block`

Syntax classes: `BlockSyntax`, `StatementSyntax`

Input

```csharp
DoWork();
Log();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
DoWork();
Log();
```

### Same-Scope Same-Line Statement Split | Multiline

SyntaxKinds: contained statements in a common `Block`

Syntax classes: `BlockSyntax`, `StatementSyntax`

Input

```csharp
DoWork(); Log();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
DoWork();
Log();
```

### Same-Scope Same-Line Statement Split | Simple Comment

SyntaxKinds: contained statements in a common `Block`

Syntax classes: `BlockSyntax`, `StatementSyntax`

Input

```csharp
DoWork(); /* keep */ Log();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
DoWork();
/* keep */
Log();
```

### Same-Scope Same-Line Statement Split | Complex Comment

SyntaxKinds: contained statements in a common `Block`

Syntax classes: `BlockSyntax`, `StatementSyntax`

Input

```csharp
DoWork(); /* next */ Log(); FinalizeWork();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
DoWork();
/* next */
Log();
FinalizeWork();
```

## Split Identifier Plus Argument List Form

### Split Identifier Plus Argument List Form | Single-line

SyntaxKinds: `InvocationExpression`, `ArgumentList`

Syntax classes: `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue(first, second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(first, second)
```

### Split Identifier Plus Argument List Form | Multiline

SyntaxKinds: `InvocationExpression`, `ArgumentList`

Syntax classes: `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue
    (firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    firstArgument,
    secondArgument,
    thirdArgument
)
```

### Split Identifier Plus Argument List Form | Simple Comment

SyntaxKinds: `InvocationExpression`, `ArgumentList`

Syntax classes: `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue
    (/* keep */ firstArgument, secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* keep */ firstArgument,
    secondArgument
)
```

### Split Identifier Plus Argument List Form | Complex Comment

SyntaxKinds: `InvocationExpression`, `ArgumentList`

Syntax classes: `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue
    (firstArgument, /* next */ secondArgument, thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    firstArgument,
    /* next */ secondArgument,
    thirdArgument
    /* trailing */
)
```

## Split Identifier Plus Generic Fallback Plus Argument List Form

### Split Identifier Plus Generic Fallback Plus Argument List Form | Single-line

SyntaxKinds: `GenericName`, `TypeArgumentList`, `InvocationExpression`, `ArgumentList`

Syntax classes: `GenericNameSyntax`, `TypeArgumentListSyntax`, `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue<TSource, TResult>(first, second)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue<TSource, TResult>(first, second)
```

### Split Identifier Plus Generic Fallback Plus Argument List Form | Multiline

SyntaxKinds: `GenericName`, `TypeArgumentList`, `InvocationExpression`, `ArgumentList`

Syntax classes: `GenericNameSyntax`, `TypeArgumentListSyntax`, `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue<VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
    (firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue<
    VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>(
    firstArgument,
    secondArgument,
    thirdArgument
)
```

### Split Identifier Plus Generic Fallback Plus Argument List Form | Simple Comment

SyntaxKinds: `GenericName`, `TypeArgumentList`, `InvocationExpression`, `ArgumentList`

Syntax classes: `GenericNameSyntax`, `TypeArgumentListSyntax`, `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue</* keep */ VeryLongTypeNameOne, VeryLongTypeNameTwo, VeryLongTypeNameThree>
    (firstArgument, secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue<
    /* keep */ VeryLongTypeNameOne,
    VeryLongTypeNameTwo,
    VeryLongTypeNameThree
>(
    firstArgument,
    secondArgument
)
```

### Split Identifier Plus Generic Fallback Plus Argument List Form | Complex Comment

SyntaxKinds: `GenericName`, `TypeArgumentList`, `InvocationExpression`, `ArgumentList`

Syntax classes: `GenericNameSyntax`, `TypeArgumentListSyntax`, `InvocationExpressionSyntax`, `ArgumentListSyntax`

Input

```csharp
GetValue<VeryLongTypeNameOne, /* next */ VeryLongTypeNameTwo, VeryLongTypeNameThree /* trailing */>
    (firstArgument, secondArgument, thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue<
    VeryLongTypeNameOne,
    /* next */ VeryLongTypeNameTwo,
    VeryLongTypeNameThree
    /* trailing */
>(
    firstArgument,
    secondArgument,
    thirdArgument
)
```

## Empty Block Comment Ownership

### Empty Block Comment Ownership | Single-line

SyntaxKinds: empty attached `()`, `[]`, `{}` block with no internal comment trigger

Syntax classes: `ArgumentListSyntax`, `BracketedArgumentListSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue()
```

### Empty Block Comment Ownership | Multiline

SyntaxKinds: empty attached `()`, `[]`, `{}` block with internal comment trigger

Syntax classes: `ArgumentListSyntax`, `BracketedArgumentListSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(/* keep */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* keep */
)
```

### Empty Block Comment Ownership | Simple Comment

SyntaxKinds: empty attached `()`, `[]`, `{}` block with one internal comment

Syntax classes: `ArgumentListSyntax`, `BracketedArgumentListSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(/* keep */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* keep */
)
```

### Empty Block Comment Ownership | Complex Comment

SyntaxKinds: empty attached `()`, `[]`, `{}` block with multiple internal comments

Syntax classes: `ArgumentListSyntax`, `BracketedArgumentListSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(/* first */ /* second */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* first */
    /* second */
)
```

## Single-Entry Block Expansion

### Single-Entry Block Expansion | Single-line

SyntaxKinds: attached single-entry block

Syntax classes: `ArgumentListSyntax`, `TupleExpressionSyntax`, `CollectionExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(firstArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(firstArgument)
```

### Single-Entry Block Expansion | Multiline

SyntaxKinds: attached single-entry block with multiline child

Syntax classes: `ArgumentListSyntax`, `TupleExpressionSyntax`, `CollectionExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(service.GetClient().GetRepository().GetValue())
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    service
        .GetClient()
        .GetRepository()
        .GetValue()
)
```

### Single-Entry Block Expansion | Simple Comment

SyntaxKinds: attached single-entry block with one comment

Syntax classes: `ArgumentListSyntax`, `TupleExpressionSyntax`, `CollectionExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(/* keep */ firstArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    /* keep */ firstArgument
)
```

### Single-Entry Block Expansion | Complex Comment

SyntaxKinds: attached single-entry block with multiline child and comments

Syntax classes: `ArgumentListSyntax`, `TupleExpressionSyntax`, `CollectionExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
GetValue(service.GetClient() /* hop */ .GetRepository().GetValue())
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
GetValue(
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
)
```

## Property-Ending Chain

### Property-Ending Chain | Single-line

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient().Repository
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service.GetClient().Repository
```

### Property-Ending Chain | Multiline

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient().GetRepository().CurrentValue
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .CurrentValue
```

### Property-Ending Chain | Simple Comment

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient() /* keep */ .CurrentValue
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* keep */
    .CurrentValue
```

### Property-Ending Chain | Complex Comment

SyntaxKinds: `SimpleMemberAccessExpression`

Syntax classes: `MemberAccessExpressionSyntax`

Input

```csharp
service.GetClient() /* next */ .GetRepository().CurrentValue
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* next */
    .GetRepository()
    .CurrentValue
```

## Invocation-Ending Chain

### Invocation-Ending Chain | Single-line

SyntaxKinds: `SimpleMemberAccessExpression`, `InvocationExpression`

Syntax classes: `MemberAccessExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
service.GetClient().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service.GetClient().GetValue()
```

### Invocation-Ending Chain | Multiline

SyntaxKinds: `SimpleMemberAccessExpression`, `InvocationExpression`

Syntax classes: `MemberAccessExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    .GetRepository()
    .GetValue()
```

### Invocation-Ending Chain | Simple Comment

SyntaxKinds: `SimpleMemberAccessExpression`, `InvocationExpression`

Syntax classes: `MemberAccessExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
service.GetClient() /* keep */ .GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* keep */
    .GetValue()
```

### Invocation-Ending Chain | Complex Comment

SyntaxKinds: `SimpleMemberAccessExpression`, `InvocationExpression`

Syntax classes: `MemberAccessExpressionSyntax`, `InvocationExpressionSyntax`

Input

```csharp
service.GetClient() /* next */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
service
    .GetClient()
    /* next */
    .GetRepository()
    .GetValue()
```

## Constructor Plus Initializer Ordering

### Constructor Plus Initializer Ordering | Single-line

SyntaxKinds: `ObjectCreationExpression`, `InitializerExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
new Person(name, age) { Address = address }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(name, age) { Address = address }
```

### Constructor Plus Initializer Ordering | Multiline

SyntaxKinds: `ObjectCreationExpression`, `InitializerExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
new Person(service.GetName(), service.GetAge()) { Address = service.GetAddress(), Phone = service.GetPhone() }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(
    service.GetName(),
    service.GetAge()
)
{
    Address = service.GetAddress(),
    Phone = service.GetPhone()
}
```

### Constructor Plus Initializer Ordering | Simple Comment

SyntaxKinds: `ObjectCreationExpression`, `InitializerExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
new Person(name, age) { /* keep */ Address = address, Phone = phone }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(name, age)
{
    /* keep */ Address = address,
    Phone = phone
}
```

### Constructor Plus Initializer Ordering | Complex Comment

SyntaxKinds: `ObjectCreationExpression`, `InitializerExpression`

Syntax classes: `ObjectCreationExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
new Person(name, age) { Address = address, /* next */ Phone = phone, Email = email /* trailing */ }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
new Person(name, age)
{
    Address = address,
    /* next */ Phone = phone,
    Email = email
    /* trailing */
}
```

## Initializer Entry Value Anchor

### Initializer Entry Value Anchor | Single-line

SyntaxKinds: initializer entry assignment inside object, collection, array, anonymous object, or `with` initializer

Syntax classes: `AssignmentExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
Name = value
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
Name = value
```

### Initializer Entry Value Anchor | Multiline

SyntaxKinds: initializer entry assignment inside object, collection, array, anonymous object, or `with` initializer

Syntax classes: `AssignmentExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
Name = service.GetClient().GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
Name =
    service
        .GetClient()
        .GetRepository()
        .GetValue()
```

### Initializer Entry Value Anchor | Simple Comment

SyntaxKinds: initializer entry assignment inside object, collection, array, anonymous object, or `with` initializer

Syntax classes: `AssignmentExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
Name = /* keep */ service.GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
Name =
    /* keep */ service.GetValue()
```

### Initializer Entry Value Anchor | Complex Comment

SyntaxKinds: initializer entry assignment inside object, collection, array, anonymous object, or `with` initializer

Syntax classes: `AssignmentExpressionSyntax`, `InitializerExpressionSyntax`

Input

```csharp
Name = service.GetClient() /* hop */ .GetRepository().GetValue()
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
Name =
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue()
```

## Parameter Modifier Attachment

### Parameter Modifier Attachment | Single-line

SyntaxKinds: parameter modifiers in signatures

Syntax classes: `ParameterSyntax`

Input

```csharp
void M(ref int value, out string name)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(ref int value, out string name)
```

### Parameter Modifier Attachment | Multiline

SyntaxKinds: parameter modifiers in signatures

Syntax classes: `ParameterSyntax`

Input

```csharp
void M(ref int firstArgument, out string secondArgument, in long thirdArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    ref int firstArgument,
    out string secondArgument,
    in long thirdArgument
)
```

### Parameter Modifier Attachment | Simple Comment

SyntaxKinds: parameter modifiers in signatures

Syntax classes: `ParameterSyntax`

Input

```csharp
void M(ref /* keep */ int firstArgument, out string secondArgument)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    ref /* keep */ int firstArgument,
    out string secondArgument
)
```

### Parameter Modifier Attachment | Complex Comment

SyntaxKinds: parameter modifiers in signatures

Syntax classes: `ParameterSyntax`

Input

```csharp
void M(ref int firstArgument, /* next */ out string secondArgument, in long thirdArgument /* trailing */)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    ref int firstArgument,
    /* next */ out string secondArgument,
    in long thirdArgument
    /* trailing */
)
```

## Expression-Bodied Member Arrow Exception

### Expression-Bodied Member Arrow Exception | Single-line

SyntaxKinds: `MethodDeclaration`, `PropertyDeclaration`, `IndexerDeclaration`, `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `PropertyDeclarationSyntax`, `IndexerDeclarationSyntax`, `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue(string first, string second) => value;
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(string first, string second) => value;
```

### Expression-Bodied Member Arrow Exception | Multiline

SyntaxKinds: `MethodDeclaration`, `PropertyDeclaration`, `IndexerDeclaration`, `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `PropertyDeclarationSyntax`, `IndexerDeclarationSyntax`, `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue(string firstArgument, string secondArgument, string thirdArgument) => service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    service.GetValue();
```

### Expression-Bodied Member Arrow Exception | Simple Comment

SyntaxKinds: `MethodDeclaration`, `PropertyDeclaration`, `IndexerDeclaration`, `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `PropertyDeclarationSyntax`, `IndexerDeclarationSyntax`, `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue(string firstArgument, string secondArgument, string thirdArgument) => /* keep */ service.GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    /* keep */ service.GetValue();
```

### Expression-Bodied Member Arrow Exception | Complex Comment

SyntaxKinds: `MethodDeclaration`, `PropertyDeclaration`, `IndexerDeclaration`, `OperatorDeclaration`, `ConversionOperatorDeclaration`, `ArrowExpressionClause`

Syntax classes: `MethodDeclarationSyntax`, `PropertyDeclarationSyntax`, `IndexerDeclarationSyntax`, `OperatorDeclarationSyntax`, `ConversionOperatorDeclarationSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
string GetValue(string firstArgument, string secondArgument, string thirdArgument) => service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Lambda Arrow Exception

### Lambda Arrow Exception | Single-line

SyntaxKinds: `ParenthesizedLambdaExpression`, `ParameterList`, `ArrowExpressionClause`

Syntax classes: `ParenthesizedLambdaExpressionSyntax`, `ParameterListSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
(first, second) => first
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(first, second) => first
```

### Lambda Arrow Exception | Multiline

SyntaxKinds: `ParenthesizedLambdaExpression`, `ParameterList`, `ArrowExpressionClause`

Syntax classes: `ParenthesizedLambdaExpressionSyntax`, `ParameterListSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
(string firstArgument, string secondArgument, string thirdArgument) => firstArgument
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    firstArgument
```

### Lambda Arrow Exception | Simple Comment

SyntaxKinds: `ParenthesizedLambdaExpression`, `ParameterList`, `ArrowExpressionClause`

Syntax classes: `ParenthesizedLambdaExpressionSyntax`, `ParameterListSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
(string firstArgument, string secondArgument, string thirdArgument) => /* keep */ firstArgument
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    /* keep */ firstArgument
```

### Lambda Arrow Exception | Complex Comment

SyntaxKinds: `ParenthesizedLambdaExpression`, `ParameterList`, `ArrowExpressionClause`

Syntax classes: `ParenthesizedLambdaExpressionSyntax`, `ParameterListSyntax`, `ArrowExpressionClauseSyntax`

Input

```csharp
(string firstArgument, string secondArgument, string thirdArgument) => service.GetClient() /* hop */ .GetRepository().GetValue();
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
(
    string firstArgument,
    string secondArgument,
    string thirdArgument
)
    =>
    service
        .GetClient()
        /* hop */
        .GetRepository()
        .GetValue();
```

## Block-Bodied Method Expression Context

### Block-Bodied Method Expression Context | Single-line

SyntaxKinds: method body containing supported expression families

Syntax classes: `MethodDeclarationSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return value; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() { return value; }
```

### Block-Bodied Method Expression Context | Multiline

SyntaxKinds: method body containing supported expression families

Syntax classes: `MethodDeclarationSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Block-Bodied Method Expression Context | Simple Comment

SyntaxKinds: method body containing supported expression families

Syntax classes: `MethodDeclarationSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        /* keep */ service.GetValue();
}
```

### Block-Bodied Method Expression Context | Complex Comment

SyntaxKinds: method body containing supported expression families

Syntax classes: `MethodDeclarationSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## Block-Bodied Constructor Expression Context

### Block-Bodied Constructor Expression Context | Single-line

SyntaxKinds: constructor body containing supported expression families

Syntax classes: `ConstructorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
C() { value = other; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C() { value = other; }
```

### Block-Bodied Constructor Expression Context | Multiline

SyntaxKinds: constructor body containing supported expression families

Syntax classes: `ConstructorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
C() { value = service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C()
{
    value =
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Block-Bodied Constructor Expression Context | Simple Comment

SyntaxKinds: constructor body containing supported expression families

Syntax classes: `ConstructorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
C() { value = /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C()
{
    value =
        /* keep */ service.GetValue();
}
```

### Block-Bodied Constructor Expression Context | Complex Comment

SyntaxKinds: constructor body containing supported expression families

Syntax classes: `ConstructorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
C() { value = service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
C()
{
    value =
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## Block-Bodied Operator Expression Context

### Block-Bodied Operator Expression Context | Single-line

SyntaxKinds: operator body containing supported expression families

Syntax classes: `OperatorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
static C operator +(C left, C right) { return left; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static C operator +(C left, C right) { return left; }
```

### Block-Bodied Operator Expression Context | Multiline

SyntaxKinds: operator body containing supported expression families

Syntax classes: `OperatorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
static string operator +(C left, C right) { return service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right)
{
    return
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Block-Bodied Operator Expression Context | Simple Comment

SyntaxKinds: operator body containing supported expression families

Syntax classes: `OperatorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
static string operator +(C left, C right) { return /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right)
{
    return
        /* keep */ service.GetValue();
}
```

### Block-Bodied Operator Expression Context | Complex Comment

SyntaxKinds: operator body containing supported expression families

Syntax classes: `OperatorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
static string operator +(C left, C right) { return service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
static string operator +(C left, C right)
{
    return
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## Block-Bodied Accessor Expression Context

### Block-Bodied Accessor Expression Context | Single-line

SyntaxKinds: accessor body containing supported expression families

Syntax classes: `AccessorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
get { return value; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
get { return value; }
```

### Block-Bodied Accessor Expression Context | Multiline

SyntaxKinds: accessor body containing supported expression families

Syntax classes: `AccessorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
get { return service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
get
{
    return
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Block-Bodied Accessor Expression Context | Simple Comment

SyntaxKinds: accessor body containing supported expression families

Syntax classes: `AccessorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
get { return /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
get
{
    return
        /* keep */ service.GetValue();
}
```

### Block-Bodied Accessor Expression Context | Complex Comment

SyntaxKinds: accessor body containing supported expression families

Syntax classes: `AccessorDeclarationSyntax`, `BlockSyntax`

Input

```csharp
get { return service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
get
{
    return
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## Block-Bodied Local Function Expression Context

### Block-Bodied Local Function Expression Context | Single-line

SyntaxKinds: local-function body containing supported expression families

Syntax classes: `LocalFunctionStatementSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return value; }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue() { return value; }
```

### Block-Bodied Local Function Expression Context | Multiline

SyntaxKinds: local-function body containing supported expression families

Syntax classes: `LocalFunctionStatementSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return service.GetClient().GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        service
            .GetClient()
            .GetRepository()
            .GetValue();
}
```

### Block-Bodied Local Function Expression Context | Simple Comment

SyntaxKinds: local-function body containing supported expression families

Syntax classes: `LocalFunctionStatementSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return /* keep */ service.GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        /* keep */ service.GetValue();
}
```

### Block-Bodied Local Function Expression Context | Complex Comment

SyntaxKinds: local-function body containing supported expression families

Syntax classes: `LocalFunctionStatementSyntax`, `BlockSyntax`

Input

```csharp
string GetValue() { return service.GetClient() /* hop */ .GetRepository().GetValue(); }
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
string GetValue()
{
    return
        service
            .GetClient()
            /* hop */
            .GetRepository()
            .GetValue();
}
```

## Attribute Argument Signature Context

### Attribute Argument Signature Context | Single-line

SyntaxKinds: `Attribute`, `AttributeArgumentList`, `Parameter`

Syntax classes: `AttributeSyntax`, `AttributeArgumentListSyntax`, `ParameterSyntax`

Input

```csharp
void M([Validate(length: 1)] string value)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M([Validate(length: 1)] string value)
```

### Attribute Argument Signature Context | Multiline

SyntaxKinds: `Attribute`, `AttributeArgumentList`, `Parameter`

Syntax classes: `AttributeSyntax`, `AttributeArgumentListSyntax`, `ParameterSyntax`

Input

```csharp
void M([Validate(service.GetClient().GetRepository().GetRule(), mode, fallback)] string value)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    [Validate(
        service
            .GetClient()
            .GetRepository()
            .GetRule(),
        mode,
        fallback
    )]
    string value
)
```

### Attribute Argument Signature Context | Simple Comment

SyntaxKinds: `Attribute`, `AttributeArgumentList`, `Parameter`

Syntax classes: `AttributeSyntax`, `AttributeArgumentListSyntax`, `ParameterSyntax`

Input

```csharp
void M([Validate(/* keep */ rule, mode)] string value)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    [Validate(
        /* keep */ rule,
        mode
    )]
    string value
)
```

### Attribute Argument Signature Context | Complex Comment

SyntaxKinds: `Attribute`, `AttributeArgumentList`, `Parameter`

Syntax classes: `AttributeSyntax`, `AttributeArgumentListSyntax`, `ParameterSyntax`

Input

```csharp
void M([Validate(firstRule, /* next */ secondRule, thirdRule /* trailing */)] string value)
```

Result
- Canonical=false
- ExpectedIndentCount=1
- ExpectedNewLine=true

Full Canonical Form

```csharp
void M(
    [Validate(
        firstRule,
        /* next */ secondRule,
        thirdRule
        /* trailing */
    )]
    string value
)
```

## Notes

- The document is now section-based instead of table-based.
- `Before` and `After` are always separate fenced blocks.
- Coverage remains uncollapsed at the individual construct-and-variant level represented here.


## Probably not covered
- Reindentation on root level
- Comments exceed max line length
```csharp
var value = ↓/* keep */ 
    service.GetValue();
```
```csharp
var value = /*comment1
    comment2
comment3*/ /* comment4
comment5
    comment6*/ /*comment7
    comment8
comment9*/
    service.GetClient().GetRepository().GetValue();
```
