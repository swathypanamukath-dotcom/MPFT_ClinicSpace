using System.Security.Claims;
using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", async (LoginRequest body, AppDbContext db,
            IPasswordHasher<User> hasher, HttpContext http, ILogger<LoginRequest> logger) =>
        {
            if (string.IsNullOrWhiteSpace(body.Email) || string.IsNullOrEmpty(body.Password))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["login"] = ["Enter your email address and password."]
                });

            var email = body.Email.Trim().ToLowerInvariant();
            var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

            var result = user is null
                ? PasswordVerificationResult.Failed
                : hasher.VerifyHashedPassword(user, user.PasswordHash, body.Password);

            if (user is null || result == PasswordVerificationResult.Failed)
            {
                // Same message whether the email or the password was wrong,
                // so the response does not reveal which accounts exist.
                logger.LogWarning("Failed sign-in attempt for {Email}", email);
                return Results.Problem(statusCode: StatusCodes.Status401Unauthorized,
                    title: "Email address or password is incorrect.");
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = hasher.HashPassword(user, body.Password);
                await db.SaveChangesAsync();
            }

            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                user.ToPrincipal(CookieAuthenticationDefaults.AuthenticationScheme));

            logger.LogInformation("User {UserId} signed in", user.Id);
            return Results.Ok(new CurrentUserDto(user.Id, user.FullName, user.Email, user.Role.ToString()));
        })
        .AllowAnonymous()
        .RequireRateLimiting("login");

        group.MapPost("/logout", async (HttpContext http) =>
        {
            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.NoContent();
        });

        // Lets the front end find out who is signed in (e.g. after a page refresh).
        group.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new CurrentUserDto(
            user.GetUserId(),
            user.FindFirstValue(ClaimTypes.Name) ?? "",
            user.FindFirstValue(ClaimTypes.Email) ?? "",
            user.FindFirstValue(ClaimTypes.Role) ?? "")));
    }
}
