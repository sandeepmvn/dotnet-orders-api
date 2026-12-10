using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using OrdersApi.Contracts;

namespace OrdersApi.Tests;

// Each factory instance gets its own uniquely named in-memory database,
// so tests never see each other's data. Seed data: 3 customers, 4 orders.
public class OrdersApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("Database:Name", $"TestDb-{Guid.NewGuid()}");
}

public class ApiTests
{
    // A fresh factory (and database) per test, to keep tests fully isolated.
    private static HttpClient NewClient(out OrdersApiFactory factory)
    {
        factory = new OrdersApiFactory();
        return factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task GetCustomers_ReturnsSeededCustomers()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var customers = await client.GetFromJsonAsync<List<CustomerDto>>("/api/customers");

        Assert.Equal(3, customers!.Count);
    }

    [Fact]
    public async Task CreateCustomer_ReturnsCreated()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("Dave", "dave@example.com"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CustomerDto>();
        Assert.Equal("Dave", created!.Name);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task CreateCustomer_MissingName_ReturnsBadRequest()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/customers", new CreateCustomerRequest("", "x@example.com"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateOrder_ComputesTotalAndDefaultsToPending()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(1, "Headphones", 3, 10m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderDto>();
        Assert.Equal(30m, order!.Total);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Contains("\"Pending\"", await client.GetStringAsync($"/api/orders/{order.Id}"));
    }

    [Fact]
    public async Task CreateOrder_UnknownCustomer_ReturnsBadRequest()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(999, "Ghost", 1, 10m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task CreateOrder_ZeroQuantity_ReturnsBadRequest()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var response = await client.PostAsJsonAsync("/api/orders", new CreateOrderRequest(1, "Nothing", 0, 10m));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteOrder_RemovesIt()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var delete = await client.DeleteAsync("/api/orders/1");
        var get = await client.GetAsync("/api/orders/1");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task GetCustomerOrders_ReturnsOnlyThatCustomersOrders()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var orders = await client.GetFromJsonAsync<List<OrderDto>>("/api/customers/1/orders");

        Assert.NotEmpty(orders!);
        Assert.All(orders!, o => Assert.Equal(1, o.CustomerId));
    }

    [Fact]
    public async Task CreateOrder_WithMalformedJson_ReturnsBadRequest()
    {
        using var client = NewClient(out var factory);
        using var _ = factory;

        var content = new StringContent("{ not valid json", System.Text.Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/orders", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}


