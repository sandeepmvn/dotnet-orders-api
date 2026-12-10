namespace OrdersApi.Contracts;

public record OrderDto(
    int Id,
    int CustomerId,
    string Product,
    int Quantity,
    decimal UnitPrice,
    decimal Total,
    OrderStatus Status,
    DateTime CreatedAt);

public record CreateOrderRequest(int CustomerId, string Product, int Quantity, decimal UnitPrice);

public record UpdateOrderRequest(string Product, int Quantity, decimal UnitPrice, OrderStatus Status);
