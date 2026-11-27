using System.Security.Claims;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Security;
using ClinicSpace.Api.Services;

namespace ClinicSpace.Api.Endpoints;

/// <summary>
/// Thin HTTP layer: works out who the user is, calls RequestService,
/// and turns the result into the right HTTP status code.
/// </summary>
public static class RequestEndpoints
{
    public static void MapRequestEndpoints(this IEndpointRouteBuilder app)
    {
        // Requester endpoints
        var requests = app.MapGroup("/api/requests").WithTags("Requests");

        requests.MapPost("", async (CreateRequestDto body, ClaimsPrincipal user, RequestService service) =>
            ToHttp(await service.CreateAsync(user.GetUserId(), body),
                created => Results.Created($"/api/requests/{created.Id}", created)))
            .RequireAuthorization(Policies.Requester);

        requests.MapGet("/mine", async (ClaimsPrincipal user, RequestService service) =>
            Results.Ok(await service.GetMineAsync(user.GetUserId())))
            .RequireAuthorization(Policies.Requester);

        // Any signed-in user; the service checks the requester owns it (or is an admin).
        requests.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, RequestService service) =>
            ToHttp(await service.GetByIdAsync(id, user.GetUserId(), user.IsAdmin())));

        // Admin endpoints
        var admin = app.MapGroup("/api/admin/requests").WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin.MapGet("", async (string? status, RequestService service) =>
            Results.Ok(await service.GetAllAsync(status)));

        admin.MapPost("/{id:int}/decision", async (int id, DecisionDto body, ClaimsPrincipal user, RequestService service) =>
            ToHttp(await service.DecideAsync(id, user.GetUserId(), body)));
    }

    private static IResult ToHttp<T>(ServiceResult<T> result, Func<T, IResult>? onOk = null) => result.Status switch
    {
        ResultStatus.Ok => onOk is null ? Results.Ok(result.Value) : onOk(result.Value!),
        ResultStatus.NotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Request not found."),
        ResultStatus.Invalid => Results.ValidationProblem(result.Errors!),
        ResultStatus.Conflict => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: result.Message),
        _ => Results.Problem()
    };
}
