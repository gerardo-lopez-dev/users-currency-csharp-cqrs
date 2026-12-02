namespace Application.Users;

public sealed record UserDto(int Id, string Name, string Email, bool IsActive);
