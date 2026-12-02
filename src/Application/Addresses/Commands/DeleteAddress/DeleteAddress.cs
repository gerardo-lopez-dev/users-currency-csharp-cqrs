using Application.Common.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Commands.DeleteAddress;

public sealed record DeleteAddressCommand(int Id) : IRequest<Unit>;

public sealed class DeleteAddressHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<DeleteAddressCommand, Unit>
{
    public async Task<Unit> Handle(
        DeleteAddressCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var address = await db.Addresses.SingleOrDefaultAsync(
            address => address.Id == request.Id,
            cancellationToken
        ) ?? throw new NotFoundException($"No existe la dirección {request.Id}.");

        db.Addresses.Remove(address);
        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
