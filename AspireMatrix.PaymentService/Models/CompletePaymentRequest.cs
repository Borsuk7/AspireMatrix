namespace AspireMatrix.PaymentService.Models;

public record CompletePaymentRequest(bool Succeeded, string? Reason);
