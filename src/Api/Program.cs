using Api.Endpoints;
using Api.Errors;
using Api.Filters;
using Application;
using Application.Common.Behaviors;
using Domain;
using FluentValidation;
using Infrastructure;
using Microsoft.AspNetCore.Identity;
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

builder.Services.AddSingleton<DatabaseInitializer>();

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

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

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

var api = app.MapGroup(string.Empty).AddEndpointFilter<ApiKeyFilter>();
api.MapUserEndpoints();
api.MapAddressEndpoints();
api.MapCurrencyEndpoints();

app.Run();

public partial class Program;
