# Recover a pending order from a completed payment

A customer can reconcile their order when payment completion was persisted but the order still shows Pending. The payment service owns payment facts. Recovery updates only the order projection. It never creates a payment or publishes a second event.

## Contract and scenarios

Call `POST /api/orders/{orderId}/recover` on the order service with the customer's bearer token and an empty body.

| ID | Condition | Expected result |
| --- | --- | --- |
| REC-01 | Missing authentication, or an unknown or other customer's order | 401 for unauthenticated requests. 404 for unknown or inaccessible orders. |
| REC-02 | The scoped order is already terminal | 200 with its status. Skip the model and payment lookup. |
| REC-03 | Agent checks payment and recommends reconciliation. Payment ID and amount match, status is terminal, and completion time is present | Atomically change Pending to Paid or Failed, copying the payment completion time and failure reason. Return 200 with status. |
| REC-04 | Missing, pending, inconsistent or unobserved payment evidence, or the agent declines | 409. Keep the order pending. |
| REC-05 | Recovery is unconfigured, the provider or payment lookup fails, or the deadline expires | 503 with generic problem details. Propagate caller cancellation. |
| REC-06 | Duplicate requests or normal payment delivery race with recovery | Only the first terminal transition writes. Subsequent recovery returns the persisted status. |
| REC-07 | All eight per-instance recovery slots are in use | Reject excess requests with 429. |
| REC-08 | A user selects **Recover order** on a pending row in the Orders page | Submit one authenticated request, show progress on that row and disable conflicting actions. Display the returned terminal status, or explain the unsuccessful outcome and allow another attempt. |
| REC-10 | Gemini returns a transient server error | Retry the failed model request once within the assessment deadline. If Gemini still fails, return 503 and show a provider-specific retry message. |

## Implementation plan

REC-09. A configured `gemini-*` model uses the Google Gemini API and its configured Google API key. OpenAI models continue to use OpenAI. Both providers use the same agent and payment-evidence checks.

1. Load the owner-scoped order. Give a Microsoft Agent Framework agent a request-local, read-only payment lookup tool. Expose normalized evidence to the model and keep customer identifiers, payment details and credentials in the service.
2. Validate the agent decision against observed evidence. Apply a conditional database update shared with the normal completion handler.
3. Bound concurrent requests and elapsed time, record structured outcomes and test both accepted and rejected decisions. Document configuration and verification in the project README.

## Verification

For REC-08, open **Orders**, submit a product and click **Recover order** before marking the payment paid or failed. An unconfirmed payment leaves the row pending. With recovery unconfigured, the row shows a service-unavailable message. A verified terminal payment updates the row and removes its recovery button.

[OrderRecoveryTests](../../AspireMatrix.Tests/OrderRecoveryTests.cs) drives the route handler, framework tool loop and conditional SQL update for REC-01 through REC-06. The replay case delivers a contradictory late event and checks the original status and timestamp. See the [run commands](../../README.md#verify).

For a deployment check, POST without a token and verify the JWT middleware returns 401. For REC-07, hold eight authenticated pending-order assessments open against a delayed test provider on one service instance and send a ninth. It should return 429 before any payment lookup or model call. Release the eight requests, then verify a subsequent request is admitted.
