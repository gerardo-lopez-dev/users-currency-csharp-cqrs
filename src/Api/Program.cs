using System.Threading.RateLimiting;
using Api.Endpoints;
using Api.Errors;
using Api.Filters;
using Api.Health;
using Application;
using Application.Common.Behaviors;
using Application.Users;
using Domain;
using FluentValidation;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = SqliteConnectionStringResolver.Resolve(
    builder.Configuration.GetConnectionString("Default")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:Default.")
);

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    DatabaseSeeder.Configure(options.UseSqlite(connectionString))
);
builder.Services.AddSingleton(new AppReadDbContextFactory(connectionString));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210_000);

builder.Services.AddMediatR(configuration =>
{
    configuration.RegisterServicesFromAssemblyContaining<AppDbContext>();
    configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddValidatorsFromAssemblyContaining<AppDbContext>();

var bulkOptions = builder.Configuration.GetSection("Bulk").Get<BulkOptions>() ?? new BulkOptions();
builder.Services.Configure<BulkOptions>(builder.Configuration.GetSection("Bulk"));

builder.WebHost.ConfigureKestrel(options =>
    options.Limits.MaxRequestBodySize = bulkOptions.MaxBodyBytes
);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddConcurrencyLimiter("bulk", limiter =>
    {
        limiter.PermitLimit = Math.Max(1, bulkOptions.MaxConcurrentRequests);
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        await context.HttpContext.Response.WriteAsJsonAsync(
            new
            {
                type = "about:blank",
                title = "Too Many Requests",
                status = StatusCodes.Status429TooManyRequests,
                detail = "Ya hay una carga masiva en curso.",
                instance = context.HttpContext.Request.Path.Value,
            },
            options: null,
            contentType: "application/problem+json",
            cancellationToken
        );
    };
});

builder.Services.AddSingleton<DatabaseInitializer>();

builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi(options =>
    options.AddDocumentTransformer<Api.OpenApi.ApiKeySecurityTransformer>()
);

var app = builder.Build();

var apiKey = app.Configuration["ApiKey:Value"];
if (
    !app.Environment.IsDevelopment()
    && (string.IsNullOrWhiteSpace(apiKey) || apiKey == "dev-only-change-me")
)
{
    throw new InvalidOperationException(
        "Configurá ApiKey__Value con una clave distinta de la de prueba."
    );
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "users-currency-csharp-cqrs v1");
    options.RoutePrefix = "swagger";
});

app.MapHealthChecks("/health");

var api = app.MapGroup(string.Empty).AddEndpointFilter<ApiKeyFilter>();
api.MapUserEndpoints();
api.MapAddressEndpoints();
api.MapCurrencyEndpoints();

app.Run();

public partial class Program;
