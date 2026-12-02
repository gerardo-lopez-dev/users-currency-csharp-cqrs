namespace Api.Contracts;

public sealed record CreateUserRequest(string Name, string Email, string? Password);

public sealed record UpdateUserRequest(string? Name, string? Email, bool? IsActive);
