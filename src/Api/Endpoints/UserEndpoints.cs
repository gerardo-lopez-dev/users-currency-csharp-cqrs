using Api.Contracts;
using Application.Users.Commands.BulkCreateUsers;
using Application.Users.Commands.CreateUser;
using Application.Users.Commands.DeleteUser;
using Application.Users.Commands.UpdateUser;
using Application.Users.Queries.GetUserById;
using Application.Users.Queries.GetUsers;
using MediatR;

namespace Api.Endpoints;

public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet(
            "/users",
            async (bool? isActive, IMediator mediator, CancellationToken cancellationToken) =>
                Results.Ok(await mediator.Send(new GetUsersQuery(isActive), cancellationToken))
        );

        group.MapPost(
            "/users",
            async (
                CreateUserRequest body,
                IMediator mediator,
                CancellationToken cancellationToken
            ) =>
            {
                var user = await mediator.Send(
                    new CreateUserCommand(body.Name, body.Email, body.Password),
                    cancellationToken
                );

                return Results.Created($"/users/{user.Id}", user);
            }
        );

        group.MapGet(
            "/users/{id:int}",
            async (int id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var user = await mediator.Send(new GetUserByIdQuery(id), cancellationToken);

                return user is null
                    ? Results.Problem(
                        statusCode: StatusCodes.Status404NotFound,
                        title: "Not Found",
                        detail: $"No existe el usuario {id}."
                    )
                    : Results.Ok(user);
            }
        );

        group.MapPut(
            "/users/{id:int}",
            async (
                int id,
                UpdateUserRequest body,
                IMediator mediator,
                CancellationToken cancellationToken
            ) =>
            {
                var user = await mediator.Send(
                    new UpdateUserCommand(id, body.Name, body.Email, body.IsActive),
                    cancellationToken
                );

                return Results.Ok(user);
            }
        );

        group
            .MapPost(
                "/users/bulk",
                async (
                    BulkCreateUsersRequest body,
                    IMediator mediator,
                    CancellationToken cancellationToken
                ) =>
                {
                    var items = (body.Users ?? [])
                        .Select(user => new BulkUserItem(user.Name, user.Email, user.Password))
                        .ToList();

                    var result = await mediator.Send(
                        new BulkCreateUsersCommand(items),
                        cancellationToken
                    );

                    return Results.Ok(result);
                }
            )
            .RequireRateLimiting("bulk");

        group.MapDelete(
            "/users/{id:int}",
            async (int id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new DeleteUserCommand(id), cancellationToken);

                return Results.NoContent();
            }
        );

        return group;
    }
}
