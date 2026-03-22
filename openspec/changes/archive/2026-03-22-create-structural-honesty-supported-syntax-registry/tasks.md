## 1. Shared Registry

- [x] 1.1 Add a shared structural-honesty supported-kinds source under `src/CodeAnalysis.CSharp/`.
- [x] 1.2 Expose shared supported-kind data for analyzer and fixer consumption.

## 2. Consumer Refactor

- [x] 2.1 Update the structural-honesty analyzer to consume the shared registry instead of maintaining its own supported-kind list.
- [x] 2.2 Update the structural-honesty code fix provider to consume the shared registry for fix targeting.
