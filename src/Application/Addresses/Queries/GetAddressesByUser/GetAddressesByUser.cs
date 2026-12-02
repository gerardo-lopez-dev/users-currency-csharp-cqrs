using Application.Common.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Queries.GetAddressesByUser;

public sealed record GetAddressesByUserQuery(int UserId) : IRequest<IReadOnlyList<AddressDto>>;

public sealed class GetAddressesByUserHandler(AppReadDbContextFactory readContextFactory)
    : IRequestHandler<GetAddressesByUserQuery, IReadOnlyList<AddressDto>>
{
    public async Task<IReadOnlyList<AddressDto>> Handle(
        GetAddressesByUserQuery request,
        CancellationToken cancellationToken
    )
    {
        await using var db = readContextFactory.CreateDbContext();

        if (!await db.Users.AnyAsync(user => user.Id == request.UserId, cancellationToken))
        {
            throw new NotFoundException($"No existe el usuario {request.UserId}.");
        }

        return await db
            .Addresses.AsNoTracking()
            .Where(address => address.UserId == request.UserId)
            .OrderBy(address => address.Id)
            .Select(address => new AddressDto(
                address.Id,
                address.UserId,
                address.Street,
                address.City,
                address.Country,
                address.ZipCode
            ))
            .ToListAsync(cancellationToken);
    }
}
