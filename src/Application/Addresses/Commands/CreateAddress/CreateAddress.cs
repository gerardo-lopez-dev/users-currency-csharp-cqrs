using Application.Common.Exceptions;
using Domain;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Commands.CreateAddress;

public sealed record CreateAddressCommand(
    int UserId,
    string Street,
    string City,
    string Country,
    string? ZipCode
) : IRequest<AddressDto>;

public sealed class CreateAddressHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<CreateAddressCommand, AddressDto>
{
    public async Task<AddressDto> Handle(
        CreateAddressCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (!await db.Users.AnyAsync(user => user.Id == request.UserId, cancellationToken))
        {
            throw new NotFoundException($"No existe el usuario {request.UserId}.");
        }

        var address = new Address
        {
            UserId = request.UserId,
            Street = request.Street.Trim(),
            City = request.City.Trim(),
            Country = request.Country.Trim(),
            ZipCode = NormalizeOptional(request.ZipCode),
        };

        db.Addresses.Add(address);
        await db.SaveChangesAsync(cancellationToken);

        return address.ToDto();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class CreateAddressValidator : AbstractValidator<CreateAddressCommand>
{
    public CreateAddressValidator()
    {
        RuleFor(command => command.Street)
            .NotEmpty()
            .WithMessage("La calle es obligatoria.")
            .MaximumLength(200)
            .WithMessage("La calle no puede superar los 200 caracteres.");

        RuleFor(command => command.City)
            .NotEmpty()
            .WithMessage("La ciudad es obligatoria.")
            .MaximumLength(100)
            .WithMessage("La ciudad no puede superar los 100 caracteres.");

        RuleFor(command => command.Country)
            .NotEmpty()
            .WithMessage("El país es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El país no puede superar los 100 caracteres.");

        RuleFor(command => command.ZipCode)
            .MaximumLength(20)
            .WithMessage("El código postal no puede superar los 20 caracteres.")
            .When(command => !string.IsNullOrWhiteSpace(command.ZipCode));
    }
}
