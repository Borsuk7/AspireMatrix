# Specification-driven development

For a behavior change, start with a numbered feature folder under `specs/`. Copy [the template](template.md), describe the observable contract and failure cases, then write the smallest implementation plan that satisfies them. Give each acceptance scenario a stable identifier. Reference it from the corresponding automated test or manual verification step.

Change the specification first when the contract changes. During review, compare the implementation, test outcomes and operational instructions with each scenario. Record verification commands and environment dependencies alongside the plan.

## Worked examples

- [Order recovery](001-order-recovery/spec.md) covers an agent coordinating payment evidence and a conditional database update.
- [Product search](002-product-search/spec.md) covers an interactive page, local search state and rendered component tests.
