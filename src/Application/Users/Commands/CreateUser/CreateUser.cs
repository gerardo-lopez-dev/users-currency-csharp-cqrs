using Application.Common.Exceptions;
using Domain;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Users.Commands.CreateUser;

public sealed record CreateUserCommand(string Name, string Email, string? Password)
    : IRequest<UserDto>;

public sealed class CreateUserHandler(
    IDbContextFactory<AppDbContext> contextFactory,
    IPasswordHasher<User> passwordHasher
) : IRequestHandler<CreateUserCommand, UserDto>
{
    public async Task<UserDto> Handle(
        CreateUserCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var email = request.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(user => user.Email == email, cancellationToken))
        {
            throw new ConflictException($"Ya existe un usuario con el email {email}.");
        }

        var user = new User { Name = request.Name.Trim(), Email = email };

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        }

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return user.ToDto();
    }
}

public sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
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

        RuleFor(command => command.Password)
            .MinimumLength(8)
            .WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .MaximumLength(100)
            .WithMessage("La contraseña no puede superar los 100 caracteres.")
            .When(command => !string.IsNullOrWhiteSpace(command.Password));
    }
}
