using Application.Common.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Users.Commands.DeleteUser;

public sealed record DeleteUserCommand(int Id) : IRequest<Unit>;

public sealed class DeleteUserHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<DeleteUserCommand, Unit>
{
    public async Task<Unit> Handle(DeleteUserCommand request, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var user = await db.Users.SingleOrDefaultAsync(
            user => user.Id == request.Id,
            cancellationToken
        ) ?? throw new NotFoundException($"No existe el usuario {request.Id}.");

        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
