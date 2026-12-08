---
name: matrix-recovery-agent
description: Modify or evaluate the AspireMatrix payment evidence tool, recovery agent decisions, or order reconciliation policy.
---

Start with specs/001-order-recovery/spec.md and AspireMatrix.OrderService/Recovery. Keep the payment tool bound to the authenticated order and memoized per assessment. Expose only the evidence classification to the model. A final APPLY response requires observed evidence that still passes the local policy.

When changing a terminal transition, inspect CompletePendingAsync and PaymentCompletedHandler together. Exercise the framework tool loop with the scripted chat client in OrderRecoveryTests, including a model that skips the tool. Verify the persisted state after repeated delivery. Keep credentials and raw provider responses out of logs.
