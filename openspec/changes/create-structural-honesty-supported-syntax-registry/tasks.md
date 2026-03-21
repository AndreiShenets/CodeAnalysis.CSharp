## 1. Shared Registry

- [ ] 1.1 Add a dedicated structural-honesty supported-syntax registry type under `src/CodeAnalysis.CSharp/`.
- [ ] 1.2 Add shared APIs for supported-kind checks and nearest-supported-ancestor resolution.

## 2. Consumer Refactor

- [ ] 2.1 Update the structural-honesty analyzer to consume the shared registry instead of maintaining its own supported-kind list.
- [ ] 2.2 Update the structural-honesty code fix provider to consume the shared registry for fix targeting.

## 3. Verification

- [ ] 3.1 Add tests that verify analyzer and fixer support discovery stays aligned through the shared registry.
