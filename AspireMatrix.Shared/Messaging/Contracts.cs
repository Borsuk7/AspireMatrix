namespace AspireMatrix.Shared.Messaging;

public record OrderCreated(Guid OrderExternalId, string CustomerExternalId, IReadOnlyList<OrderItem> Items, decimal Total);

public record OrderItem(Guid ProductId, int Quantity, decimal UnitPrice);

public record PaymentCompleted(Guid OrderExternalId, bool Succeeded, string? Reason);

public record NotificationRequested(Guid OrderId, string Message);
