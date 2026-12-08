using Microsoft.Extensions.AI;

namespace AspireMatrix.OrderService.Recovery;

public sealed class RecoveryAgent(PaymentLookup payments, IChatClient? model = null)
{
    public async Task<PaymentEvidence?> AssessAsync(Guid orderId, decimal total, string bearer, CancellationToken token)
    {
        if (model is null)
            throw new InvalidOperationException("Recovery model is unconfigured.");

        // Cache evidence for this run even if the model calls the tool multiple times.
        var lookup = new Lazy<Task<PaymentEvidence?>>(() => payments.GetAsync(orderId, bearer, token));
        async Task<string> InspectPayment()
        {
            var evidence = await lookup.Value;
            return evidence?.CanReconcile(orderId, total) == true ? "verified_terminal" : "unconfirmed";
        }

        var agent = model.AsAIAgent(name: "OrderRecovery",
            instructions: "Inspect the payment using inspect_payment. Reply APPLY only for verified_terminal. Otherwise reply REVIEW.",
            tools: [AIFunctionFactory.Create(InspectPayment, "inspect_payment")]);
        var response = await agent.RunAsync("Assess this pending order.", cancellationToken: token);
        var observed = lookup.IsValueCreated ? await lookup.Value : null;
        return response.Text.Trim() == "APPLY" && observed?.CanReconcile(orderId, total) == true ? observed : null;
    }
}
