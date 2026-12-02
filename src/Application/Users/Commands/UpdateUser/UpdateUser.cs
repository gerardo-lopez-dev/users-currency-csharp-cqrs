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

        if (!string.IsNullOrWhiteSpace(request.Name))
        {
            user.Name = request.Name.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim().ToLowerInvariant();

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

            user.Email = email;
        }

        if (request.IsActive is { } isActive)
        {
            user.IsActive = isActive;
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
            .WithMessage("El nombre no puede superar los 100 caracteres.")
            .When(command => command.Name is not null);

        RuleFor(command => command.Email)
            .EmailAddress()
            .WithMessage("El email no tiene un formato válido.")
            .MaximumLength(256)
            .WithMessage("El email no puede superar los 256 caracteres.")
            .When(command => command.Email is not null);
    }
}
