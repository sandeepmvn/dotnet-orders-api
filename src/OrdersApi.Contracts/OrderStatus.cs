using System.Text.Json.Serialization;

namespace OrdersApi.Contracts;

// Serialized as a string ("Pending", "Shipped", ...) in JSON and OpenAPI.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrderStatus
{
    Pending,
    Shipped,
    Delivered,
    Cancelled
}
