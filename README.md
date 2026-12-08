# AspireMatrix

AspireMatrix is a .NET 10 Aspire sample with separate catalog, order, payment, notification and authentication services. Start with the [SDD guide](specs/README.md) to develop a feature or the [order recovery contract](specs/001-order-recovery/spec.md) to inspect the worked example.

## Run order recovery

Use the .NET 10 SDK, Aspire CLI and a running Docker engine. Configure the order service with a tool-calling model and a key issued by the same provider. A model ID starting with `gemini-`, such as `gemini-3.1-flash-lite`, selects the Google Gemini Developer API and requires a Google AI Studio key. Other model IDs use OpenAI Chat Completions. In development, save these settings in the order-service user-secrets store and restart the service after changing them. For deployment, inject `Recovery__ApiKey` from the secret manager and `Recovery__Model` as configuration.

```powershell
dotnet user-secrets set "Recovery:Model" "<model-id>" --project AspireMatrix.OrderService
dotnet user-secrets set "Recovery:ApiKey" "<api-key>" --project AspireMatrix.OrderService
aspire start
```

Open **webfrontend → Orders** from the Aspire dashboard. Create an order and click **Recover order** on its pending row. The result appears beside the button. A fresh unpaid order exercises the unconfirmed-payment path. A pending order whose payment already completed exercises reconciliation.

To call the API directly, use the order-service URL from the Aspire dashboard and the access token belonging to the customer who placed the order. This example assumes those values and the order GUID are in PowerShell variables.

```powershell
Invoke-RestMethod -Method Post -Uri "$orderServiceUrl/api/orders/$orderId/recover" -Headers @{ Authorization = "Bearer $accessToken" }
```

A successful request returns `{"status":"Paid"}` or `{"status":"Failed"}`. Existing terminal orders skip the agent. For pending orders, the model calls a read-only payment tool and sees only a classification. The order service checks the payment ID, total, completion time and status before applying the transition. A retry after a lost response reads the committed state.

Inspect the order-service request trace and structured logs in Aspire. A 409 means payment could not be confirmed. A 429 means all eight per-instance recovery slots are occupied. A 503 means configuration or a dependency prevented assessment, including expiration of the 30-second assessment deadline. Check the logged error type and timeout flag. A missing model configuration affects only pending-order recovery.

## Verify

```powershell
dotnet build AspireMatrix.slnx
dotnet run --project AspireMatrix.Tests --no-build -- --filter-class AspireMatrix.Tests.OrderRecoveryTests
dotnet test AspireMatrix.Tests --no-build
```

The recovery cases use SQLite and the real Microsoft Agent Framework function-calling loop with a scripted chat client. The full suite also starts the distributed application and needs Docker. To check live provider integration, use a pending order owned by the caller and inspect the payment GET span and recovery outcome. An ordinary pending payment should produce 409.
