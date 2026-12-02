using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery(bool? IsActive) : IRequest<IReadOnlyList<UserDto>>;

public sealed class GetUsersHandler(AppReadDbContextFactory readContextFactory)
    : IRequestHandler<GetUsersQuery, IReadOnlyList<UserDto>>
{
    public async Task<IReadOnlyList<UserDto>> Handle(
        GetUsersQuery request,
        CancellationToken cancellationToken
    )
    {
        await using var db = readContextFactory.CreateDbContext();

        var query = db.Users.AsNoTracking();

        if (request.IsActive is { } isActive)
        {
            query = query.Where(user => user.IsActive == isActive);
        }

        return await query
            .OrderBy(user => user.Id)
            .Select(user => new UserDto(user.Id, user.Name, user.Email, user.IsActive))
            .ToListAsync(cancellationToken);
    }
}
