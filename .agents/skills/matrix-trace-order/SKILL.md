---
name: matrix-trace-order
description: Diagnose an AspireMatrix order stuck in Pending using the service topology, payment evidence, traces and recovery outcomes.
---

Resolve resource names in AspireMatrix.Shared/ResourceNames.cs and connections in AspireMatrix.AppHost/AppHost.cs. Follow order creation into the order-events queue, the payment row, the payment-events queue and PaymentCompletedHandler. A persisted payment and a pending order can coexist after event publication fails.

Use the Aspire dashboard to correlate the order ID with order-service structured logs and the payment GET span. For recovery, 409 means the assessment found insufficient evidence, 429 means local concurrency is exhausted, and 503 points to model configuration, a dependency failure or the assessment deadline. Inspect ErrorType and TimedOut on the warning. Diagnosis is read-only. Run the recovery POST only when the user requests a repair and supplies an authorized customer session.
