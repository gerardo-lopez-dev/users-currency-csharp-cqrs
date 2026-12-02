using Domain;

namespace Application.Users;

public static class UserMappings
{
    public static UserDto ToDto(this User user) =>
        new(user.Id, user.Name, user.Email, user.IsActive);
}
