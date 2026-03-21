## Why

The formatter requirements already treat line endings as part of the supported MVP configuration surface, but the current test helpers cannot express `end_of_line` cases. That leaves a gap where line-ending behavior may be implemented or changed without first-class test coverage.

## What Changes

- Add a focused capability for structural-honesty test configuration coverage of `end_of_line` values.
- Define expected behavior for explicit `lf` and `crlf` settings and for inferred line endings when the option is absent.
- Establish that the first structural-honesty syntax-family slice must be able to reuse this coverage model.
- Use `/mnt/s/Projects/CodeAnalysis.CSharp-main` as a reference source for implementation examples while keeping this repository's requirements and conventions authoritative.

## Capabilities

### New Capabilities
- `structural-honesty-end-of-line-test-support`: Test infrastructure and specification coverage for structural-honesty line-ending configuration behavior.

### Modified Capabilities

## Impact

- Affects structural-honesty test helpers under `tests/CodeAnalysis.CSharp.Tests/Testing/`.
- Affects structural-honesty test expectations for configuration-sensitive fixer output.
- Introduces no new runtime dependencies or public package APIs.
