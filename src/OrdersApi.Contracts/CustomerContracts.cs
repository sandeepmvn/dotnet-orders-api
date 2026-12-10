namespace OrdersApi.Contracts;

public record CustomerDto(int Id, string Name, string Email);

public record CreateCustomerRequest(string Name, string Email);

public record UpdateCustomerRequest(string Name, string Email);
