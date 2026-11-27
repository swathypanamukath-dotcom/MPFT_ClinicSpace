using System.Threading.RateLimiting;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Email;
using ClinicSpace.Api.Endpoints;
using ClinicSpace.Api.Security;
using ClinicSpace.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Routing;

var builder = WebApplication.CreateBuilder(args);

// ---------- Data ----------
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("ClinicSpace")));

// PBKDF2 password hashing from ASP.NET Core Identity (salted, iterated).
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// ---------- Authentication: HttpOnly cookie ----------
// The React app is served from the same origin (via the Vite proxy in development),
// so a cookie is simpler and safer than storing a token in the browser:
// JavaScript cannot read an HttpOnly cookie. In a live service this would be
// replaced by Microsoft Entra ID sign-in.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "ClinicSpace.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;          // blocks cross-site requests (CSRF)
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // Always in production (HTTPS)
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;

        // An API should answer 401/403, not redirect to a login page.
        o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
        o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    });

// ---------- Authorisation: secure by default ----------
// Every endpoint requires a signed-in user unless it is explicitly marked AllowAnonymous.
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Policies.Admin, p => p.RequireRole(nameof(UserRole.Admin)))
    .AddPolicy(Policies.Requester, p => p.RequireRole(nameof(UserRole.Requester)));

// Slow down password guessing: 10 sign-in attempts per minute per IP address.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

// ---------- Application services ----------
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RequestService>();

builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection(EmailOptions.Section));
if (string.Equals(builder.Configuration["Email:Mode"], "Smtp", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
else
    builder.Services.AddScoped<IEmailSender, FileEmailSender>();

// Badly formed JSON is the caller's mistake: answer 400 Bad Request
// rather than throwing an exception that becomes a 500.
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = false);

builder.Services.AddProblemDetails();   // consistent JSON error responses

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Apply migrations and seed test data on start-up (development convenience only).
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(db,
        scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>(),
        app.Logger);
}

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapAuthEndpoints();
app.MapLocationEndpoints();
app.MapRequestEndpoints();

app.Run();
