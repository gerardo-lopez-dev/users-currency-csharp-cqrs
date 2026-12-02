using Application.Common.Exceptions;
using Domain;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Currencies.Commands.CreateCurrency;

public sealed record CreateCurrencyCommand(string Code, string Name, decimal RateToBase)
    : IRequest<CurrencyDto>;

public sealed class CreateCurrencyHandler(IDbContextFactory<AppDbContext> contextFactory)
    : IRequestHandler<CreateCurrencyCommand, CurrencyDto>
{
    public async Task<CurrencyDto> Handle(
        CreateCurrencyCommand request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var code = request.Code.Trim().ToUpperInvariant();

        if (await db.Currencies.AnyAsync(currency => currency.Code == code, cancellationToken))
        {
            throw new ConflictException($"Ya existe la moneda {code}.");
        }

        var currency = new Currency
        {
            Code = code,
            Name = request.Name.Trim(),
            RateToBase = request.RateToBase,
        };

        db.Currencies.Add(currency);
        await db.SaveChangesAsync(cancellationToken);

        return currency.ToDto();
    }
}

public sealed class CreateCurrencyValidator : AbstractValidator<CreateCurrencyCommand>
{
    public CreateCurrencyValidator()
    {
        RuleFor(command => command.Code)
            .NotEmpty()
            .WithMessage("El código es obligatorio.")
            .MaximumLength(10)
            .WithMessage("El código no puede superar los 10 caracteres.");

        RuleFor(command => command.Name)
            .NotEmpty()
            .WithMessage("El nombre es obligatorio.")
            .MaximumLength(100)
            .WithMessage("El nombre no puede superar los 100 caracteres.");

        RuleFor(command => command.RateToBase)
            .GreaterThan(0)
            .WithMessage("La tasa debe ser mayor que cero.");
    }
}
