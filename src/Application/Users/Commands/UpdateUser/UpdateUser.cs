using Application.Common.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Users.Commands.UpdateUser;

public sealed record UpdateUserCommand(int Id, string? Name, string? Email, bool? IsActive)
    : IRequest<UserDto>;

public sealed class UpdateUserHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<UpdateUserCommand, UserDto>
{
    public async Task<UserDto> Handle(
        UpdateUserCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var user = await db.Users.SingleOrDefaultAsync(
            user => user.Id == request.Id,
            cancellationToken
        ) ?? throw new NotFoundException($"No existe el usuario {request.Id}.");

        var email = request.Email!.Trim().ToLowerInvariant();

        if (
            email != user.Email
            && await db.Users.AnyAsync(
                other => other.Email == email && other.Id != request.Id,
                cancellationToken
            )
        )
        {
            throw new ConflictException($"Ya existe un usuario con el email {email}.");
        }

        user.Rename(request.Name!.Trim());
        user.ChangeEmail(email);

        if (request.IsActive!.Value)
        {
            user.Activate();
        }
        else
        {
            user.Deactivate();
        }

        await db.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }
}

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserValidator()
    {
        RuleFor(command => command.Name)
            .NotEmpty()
            .WithMessage("El nombre es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(command => command.Email)
            .NotEmpty()
            .WithMessage("El email es obligatorio.")
            .EmailAddress()
            .WithMessage("El email no tiene un formato válido.")
            .MaximumLength(256)
            .WithMessage("El email no puede superar los 256 caracteres.");

        RuleFor(command => command.IsActive)
            .NotNull()
            .WithMessage("El campo isActive es obligatorio.");
    }
}
