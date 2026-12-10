using Microsoft.EntityFrameworkCore;
using OrdersApi.Data;
using OrdersApi.Endpoints;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// In-memory database. The name can be overridden via configuration ("Database:Name"),
// which the tests use to give every test its own isolated database.
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseInMemoryDatabase(sp.GetRequiredService<IConfiguration>()["Database:Name"] ?? "OrdersDb"));

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

// Seed demo data at startup.
using (var scope = app.Services.CreateScope())
{
    AppDbContext.Seed(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

// Bad request bodies (e.g. malformed JSON) become 400 ProblemDetails instead of 500.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    StatusCodeSelector = ex => ex is BadHttpRequestException bad ? bad.StatusCode : StatusCodes.Status500InternalServerError
});

// OpenAPI + Scalar UI are enabled in every environment (this is a demo).
app.MapOpenApi();
app.MapScalarApiReference();   // served at /scalar
app.MapGet("/", () => TypedResults.Redirect("/scalar")).ExcludeFromDescription();

app.MapGet("/health", () => TypedResults.Ok(new { status = "healthy" })).WithTags("Health");
app.MapCustomerEndpoints();
app.MapOrderEndpoints();

app.Run();

// Makes Program visible to WebApplicationFactory<Program> in the tests.
public partial class Program { }
