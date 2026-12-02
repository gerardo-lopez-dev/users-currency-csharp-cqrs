using Application.Common.Exceptions;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Addresses.Commands.UpdateAddress;

public sealed record UpdateAddressCommand(
    int Id,
    string? Street,
    string? City,
    string? Country,
    string? ZipCode
) : IRequest<AddressDto>;

public sealed class UpdateAddressHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<UpdateAddressCommand, AddressDto>
{
    public async Task<AddressDto> Handle(
        UpdateAddressCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var address = await db.Addresses.SingleOrDefaultAsync(
            address => address.Id == request.Id,
            cancellationToken
        ) ?? throw new NotFoundException($"No existe la dirección {request.Id}.");

        if (!string.IsNullOrWhiteSpace(request.Street))
        {
            address.Street = request.Street.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.City))
        {
            address.City = request.City.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Country))
        {
            address.Country = request.Country.Trim();
        }

        if (request.ZipCode is not null)
        {
            address.ZipCode = string.IsNullOrWhiteSpace(request.ZipCode)
                ? null
                : request.ZipCode.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        return address.ToDto();
    }
}

public sealed class UpdateAddressValidator : AbstractValidator<UpdateAddressCommand>
{
    public UpdateAddressValidator()
    {
        RuleFor(command => command.Street)
            .NotEmpty()
            .WithMessage("La calle es obligatoria.")
            .MaximumLength(200)
            .WithMessage("La calle no puede superar los 200 caracteres.")
            .When(command => command.Street is not null);

        RuleFor(command => command.City)
            .NotEmpty()
            .WithMessage("La ciudad es obligatoria.")
            .MaximumLength(100)
            .WithMessage("La ciudad no puede superar los 100 caracteres.")
            .When(command => command.City is not null);

        RuleFor(command => command.Country)
            .NotEmpty()
            .WithMessage("El país es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El país no puede superar los 100 caracteres.")
            .When(command => command.Country is not null);

        RuleFor(command => command.ZipCode)
            .MaximumLength(20)
            .WithMessage("El código postal no puede superar los 20 caracteres.")
            .When(command => command.ZipCode is not null);
    }
}
