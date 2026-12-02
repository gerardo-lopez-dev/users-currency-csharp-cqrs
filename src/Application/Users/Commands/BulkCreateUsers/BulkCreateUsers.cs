using Application.Common;
using Application.Users.Commands.CreateUser;
using Domain;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Users.Commands.BulkCreateUsers;

public sealed record BulkUserItem(string Name, string Email, string? Password);

public sealed record BulkCreateUsersCommand(IReadOnlyList<BulkUserItem> Users)
    : IRequest<BulkCreateUsersResult>;

public sealed record BulkItemError(int Index, string? Email, string Reason);

public sealed record BulkCreateUsersResult(
    int Total,
    int Created,
    int Failed,
    IReadOnlyList<BulkItemError> Errors
);

public sealed class BulkCreateUsersHandler(
    IDbContextFactory<AppDbContext> contextFactory,
    IPasswordHasher<User> passwordHasher,
    IValidator<CreateUserCommand> itemValidator,
    ILogger<BulkCreateUsersHandler> logger
) : IRequestHandler<BulkCreateUsersCommand, BulkCreateUsersResult>
{
    public async Task<BulkCreateUsersResult> Handle(
        BulkCreateUsersCommand request,
        CancellationToken cancellationToken
    )
    {
        var users = request.Users;
        var errors = new List<BulkItemError>();
        var candidates = new List<(int Index, BulkUserItem Item, string Email)>();

        for (var index = 0; index < users.Count; index++)
        {
            var item = users[index];
            var email = Normalize(item.Email);

            var validation = await itemValidator.ValidateAsync(
                new CreateUserCommand(item.Name, item.Email, item.Password),
                cancellationToken
            );

            if (!validation.IsValid)
            {
                errors.Add(
                    new BulkItemError(
                        index,
                        email,
                        string.Join(" ", validation.Errors.Select(failure => failure.ErrorMessage))
                    )
                );

                continue;
            }

            candidates.Add((index, item, email));
        }

        var seen = new HashSet<string>();
        var duplicatesRemoved = new List<(int Index, BulkUserItem Item, string Email)>();
        foreach (var candidate in candidates)
        {
            if (!seen.Add(candidate.Email))
            {
                errors.Add(
                    new BulkItemError(
                        candidate.Index,
                        candidate.Email,
                        "Email repetido dentro del lote."
                    )
                );

                continue;
            }

            duplicatesRemoved.Add(candidate);
        }

        var existingEmails = await LoadExistingEmailsAsync(
            duplicatesRemoved.Select(candidate => candidate.Email).ToList(),
            cancellationToken
        );

        var pending = new List<(int Index, BulkUserItem Item, string Email)>();
        foreach (var candidate in duplicatesRemoved)
        {
            if (existingEmails.Contains(candidate.Email))
            {
                errors.Add(
                    new BulkItemError(
                        candidate.Index,
                        candidate.Email,
                        $"Ya existe un usuario con el email {candidate.Email}."
                    )
                );

                continue;
            }

            pending.Add(candidate);
        }

        var outcomes = new string?[pending.Count];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, pending.Count),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken,
            },
            async (position, token) =>
            {
                var (_, item, email) = pending[position];
                try
                {
                    await using var db = await contextFactory.CreateDbContextAsync(token);

                    var user = new User { Name = item.Name.Trim(), Email = email };

                    if (!string.IsNullOrWhiteSpace(item.Password))
                    {
                        user.PasswordHash = passwordHasher.HashPassword(user, item.Password);
                    }

                    db.Users.Add(user);
                    await db.SaveChangesAsync(token);
                }
                catch (DbUpdateException exception) when (!token.IsCancellationRequested)
                {
                    if (SqliteErrors.IsUniqueViolation(exception))
                    {
                        outcomes[position] = $"Ya existe un usuario con el email {email}.";
                    }
                    else
                    {
                        logger.LogError(
                            exception,
                            "No se pudo guardar el usuario {Email} en la carga masiva.",
                            email
                        );

                        outcomes[position] =
                            $"No se pudo guardar el usuario {email} ({exception.GetType().Name}).";
                    }
                }
                catch (Exception exception) when (!token.IsCancellationRequested)
                {
                    logger.LogError(
                        exception,
                        "No se pudo crear el usuario {Email} en la carga masiva.",
                        email
                    );

                    outcomes[position] =
                        $"No se pudo crear el usuario {email} ({exception.GetType().Name}).";
                }
            }
        );

        for (var position = 0; position < pending.Count; position++)
        {
            if (outcomes[position] is { } reason)
            {
                errors.Add(
                    new BulkItemError(pending[position].Index, pending[position].Email, reason)
                );
            }
        }

        var created = pending.Count - outcomes.Count(reason => reason is not null);

        return new BulkCreateUsersResult(
            users.Count,
            created,
            errors.Count,
            errors.OrderBy(error => error.Index).ToList()
        );
    }

    private async Task<HashSet<string>> LoadExistingEmailsAsync(
        IReadOnlyList<string> emails,
        CancellationToken cancellationToken
    )
    {
        if (emails.Count == 0)
        {
            return [];
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var existing = await db
            .Users.AsNoTracking()
            .Where(user => emails.Contains(user.Email))
            .Select(user => user.Email)
            .ToListAsync(cancellationToken);

        return existing.ToHashSet();
    }

    private static string Normalize(string? email) =>
        (email ?? string.Empty).Trim().ToLowerInvariant();
}

public sealed class BulkCreateUsersValidator : AbstractValidator<BulkCreateUsersCommand>
{
    public BulkCreateUsersValidator(IOptions<BulkOptions> options)
    {
        var maxItems = Math.Max(1, options.Value.MaxItems);

        RuleFor(command => command.Users)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("El lote debe traer al menos un usuario.")
            .Must(users => users.Count <= maxItems)
            .WithMessage($"El lote no puede superar los {maxItems} usuarios.");
    }
}
