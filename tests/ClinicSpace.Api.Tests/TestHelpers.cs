using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Email;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Tests;

/// <summary>A clock that stays at a fixed time, so date rules can be tested reliably.</summary>
public sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

/// <summary>Records emails instead of sending them.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    public List<EmailMessage> Sent { get; } = new();
    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        Sent.Add(message);
        return Task.CompletedTask;
    }
}

/// <summary>Simulates the mail server being down.</summary>
public sealed class FailingEmailSender : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken ct = default) =>
        throw new InvalidOperationException("SMTP server unavailable");
}

/// <summary>
/// Fresh in-memory SQLite database per test, with one building and three users.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;
    public AppDbContext Db { get; }

    public int BuildingId { get; }
    public int RequesterId { get; }
    public int OtherRequesterId { get; }
    public int AdminId { get; }

    // 1 December 2026, 10:00 UK time (GMT, so the same as UTC)
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        Db.Database.EnsureCreated();

        var region = new Region { Name = "Staffordshire" };
        var site = new Site { Name = "Stafford Community Health Hub", Region = region };
        var building = new Building { Name = "Alder House", Site = site };
        Db.Buildings.Add(building);

        User NewUser(string name, string email, UserRole role) => new()
        {
            FullName = name, Email = email, Role = role, PasswordHash = "not-used", CreatedAtUtc = Now.UtcDateTime
        };
        var requester = NewUser("Riley Green", "riley.green@example.nhs.uk", UserRole.Requester);
        var other = NewUser("Alex Evans", "alex.evans@example.nhs.uk", UserRole.Requester);
        var admin = NewUser("Pat Jones", "pat.jones@example.nhs.uk", UserRole.Admin);
        Db.Users.AddRange(requester, other, admin);
        Db.SaveChanges();

        BuildingId = building.Id;
        RequesterId = requester.Id;
        OtherRequesterId = other.Id;
        AdminId = admin.Id;
    }

    public CreateRequestDto ValidRequest() => new(
        CostCode: "cc-1234",
        BudgetHolderName: "Jo Smith",
        BudgetHolderEmail: "jo.smith@example.nhs.uk",
        BuildingId: BuildingId,
        StartDateTime: new DateTime(2026, 12, 10, 9, 0, 0),
        EndDateTime: new DateTime(2026, 12, 10, 12, 0, 0),
        SinkRequired: true,
        ClinicalCouchRequired: false,
        AdditionalRequirements: "  Wheelchair access  ",
        TermsAccepted: true);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
