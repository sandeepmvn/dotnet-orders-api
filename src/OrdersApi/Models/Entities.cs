using OrdersApi.Contracts;

namespace OrdersApi.Models;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public List<Order> Orders { get; set; } = [];

    public CustomerDto ToDto() => new(Id, Name, Email);
}

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Computed, not stored
    public decimal Total => Quantity * UnitPrice;

    public OrderDto ToDto() => new(Id, CustomerId, Product, Quantity, UnitPrice, Total, Status, CreatedAt);
}
