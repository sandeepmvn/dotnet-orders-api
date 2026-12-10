using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrdersApi.Contracts;
using OrdersApi.Data;
using OrdersApi.Models;

namespace OrdersApi.Endpoints;

public static class CustomerEndpoints
{
    public static IEndpointRouteBuilder MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers").WithTags("Customers");

        group.MapGet("/", async (AppDbContext db) =>
            TypedResults.Ok(await db.Customers.AsNoTracking().OrderBy(c => c.Id).Select(c => c.ToDto()).ToListAsync()));

        group.MapGet("/{id:int}", async Task<Results<Ok<CustomerDto>, NotFound>> (int id, AppDbContext db) =>
            await db.Customers.FindAsync(id) is { } customer
                ? TypedResults.Ok(customer.ToDto())
                : TypedResults.NotFound());

        group.MapGet("/{id:int}/orders", async Task<Results<Ok<List<OrderDto>>, NotFound>> (int id, AppDbContext db) =>
        {
            if (!await db.Customers.AnyAsync(c => c.Id == id)) return TypedResults.NotFound();
            var orders = await db.Orders.AsNoTracking()
                .Where(o => o.CustomerId == id).OrderBy(o => o.Id)
                .ToListAsync();
            return TypedResults.Ok(orders.Select(o => o.ToDto()).ToList());
        });

        group.MapPost("/", async Task<Results<Created<CustomerDto>, ValidationProblem>> (CreateCustomerRequest request, AppDbContext db) =>
        {
            if (Validate(request.Name, request.Email) is { } errors) return TypedResults.ValidationProblem(errors);

            var customer = new Customer { Name = request.Name.Trim(), Email = request.Email.Trim() };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            return TypedResults.Created($"/api/customers/{customer.Id}", customer.ToDto());
        });

        group.MapPut("/{id:int}", async Task<Results<Ok<CustomerDto>, NotFound, ValidationProblem>> (int id, UpdateCustomerRequest request, AppDbContext db) =>
        {
            if (Validate(request.Name, request.Email) is { } errors) return TypedResults.ValidationProblem(errors);
            if (await db.Customers.FindAsync(id) is not { } customer) return TypedResults.NotFound();

            customer.Name = request.Name.Trim();
            customer.Email = request.Email.Trim();
            await db.SaveChangesAsync();
            return TypedResults.Ok(customer.ToDto());
        });

        group.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (int id, AppDbContext db) =>
        {
            if (await db.Customers.FindAsync(id) is not { } customer) return TypedResults.NotFound();

            // Remove the customer's orders too (the in-memory provider does not cascade for us).
            db.Orders.RemoveRange(db.Orders.Where(o => o.CustomerId == id));
            db.Customers.Remove(customer);
            await db.SaveChangesAsync();
            return TypedResults.NoContent();
        });

        return app;
    }

    // Name and Email are required.
    private static Dictionary<string, string[]>? Validate(string? name, string? email)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(name)) errors["name"] = ["Name is required."];
        if (string.IsNullOrWhiteSpace(email)) errors["email"] = ["Email is required."];
        return errors.Count > 0 ? errors : null;
    }
}
