using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Contracts;
using OrdersApi.Data;
using OrdersApi.Models;

namespace OrdersApi.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapGet("/", async (AppDbContext db) =>
        {
            var orders = await db.Orders.AsNoTracking().OrderBy(o => o.Id).ToListAsync();
            return TypedResults.Ok(orders.Select(o => o.ToDto()).ToList());
        });

        group.MapGet("/{id:int}", async Task<Results<Ok<OrderDto>, NotFound>> (int id, AppDbContext db) =>
            await db.Orders.FindAsync(id) is { } order
                ? TypedResults.Ok(order.ToDto())
                : TypedResults.NotFound());

        group.MapPost("/", async Task<Results<Created<OrderDto>, ValidationProblem, ProblemHttpResult>> (CreateOrderRequest request, AppDbContext db) =>
        {
            if (Validate(request.Product, request.Quantity, request.UnitPrice) is { } errors)
                return TypedResults.ValidationProblem(errors);

            if (!await db.Customers.AnyAsync(c => c.Id == request.CustomerId))
                return TypedResults.Problem(
                    title: "Unknown customer",
                    detail: $"Customer {request.CustomerId} does not exist.",
                    statusCode: StatusCodes.Status400BadRequest);

            var order = new Order
            {
                CustomerId = request.CustomerId,
                Product = request.Product.Trim(),
                Quantity = request.Quantity,
                UnitPrice = request.UnitPrice
            };
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/orders/{order.Id}", order.ToDto());
        });

        group.MapPut("/{id:int}", async Task<Results<Ok<OrderDto>, NotFound, ValidationProblem>> (int id, UpdateOrderRequest request, AppDbContext db) =>
        {
            if (Validate(request.Product, request.Quantity, request.UnitPrice) is { } errors)
                return TypedResults.ValidationProblem(errors);
            if (await db.Orders.FindAsync(id) is not { } order) return TypedResults.NotFound();

            order.Product = request.Product.Trim();
            order.Quantity = request.Quantity;
            order.UnitPrice = request.UnitPrice;
            order.Status = request.Status;
            await db.SaveChangesAsync();
            return TypedResults.Ok(order.ToDto());
        });

        group.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (int id, AppDbContext db) =>
        {
            if (await db.Orders.FindAsync(id) is not { } order) return TypedResults.NotFound();
            db.Orders.Remove(order);
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        });

        return app;
    }

    private static Dictionary<string, string[]>? Validate(string? product, int quantity, decimal unitPrice)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(product)) errors["product"] = ["Product is required."];
        if (quantity <= 0) errors["quantity"] = ["Quantity must be greater than 0."];
        if (unitPrice < 0) errors["unitPrice"] = ["UnitPrice cannot be negative."];
        return errors.Count > 0 ? errors : null;
    }
}


