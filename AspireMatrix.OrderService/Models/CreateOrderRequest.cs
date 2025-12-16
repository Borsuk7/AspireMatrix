namespace AspireMatrix.OrderService.Models;

public record CreateOrderRequest(Guid ProductId, int Quantity);
