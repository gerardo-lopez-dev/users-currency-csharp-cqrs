using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Users.Queries.GetUserById;

public sealed record GetUserByIdQuery(int Id) : IRequest<UserDto?>;

public sealed class GetUserByIdHandler(AppReadDbContextFactory readContextFactory)
    : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    public async Task<UserDto?> Handle(
        GetUserByIdQuery request,
        CancellationToken cancellationToken
    )
    {
        await using var db = readContextFactory.CreateDbContext();

        return await db
            .Users.AsNoTracking()
            .Where(user => user.Id == request.Id)
            .Select(user => new UserDto(user.Id, user.Name, user.Email, user.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
