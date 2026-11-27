using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Email;
using ClinicSpace.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace ClinicSpace.Api.Tests;

public class RequestServiceTests : IDisposable
{
    private readonly TestDatabase _t = new();
    private readonly FakeEmailSender _email = new();

    private RequestService Service(IEmailSender? sender = null) =>
        new(_t.Db, sender ?? _email, new FixedTimeProvider(TestDatabase.Now), NullLogger<RequestService>.Instance);

    private async Task<int> CreateRequestAsync()
    {
        var result = await Service().CreateAsync(_t.RequesterId, _t.ValidRequest());
        Assert.Equal(ResultStatus.Ok, result.Status);
        return result.Value!.Id;
    }

    // ---------- Creating ----------

    [Fact]
    public async Task Create_saves_request_as_Submitted_for_the_signed_in_user()
    {
        var result = await Service().CreateAsync(_t.RequesterId, _t.ValidRequest());

        Assert.Equal(ResultStatus.Ok, result.Status);
        var saved = await _t.Db.Requests.SingleAsync();
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Equal(_t.RequesterId, saved.RequesterId);
        Assert.Equal("CC-1234", saved.CostCode);                       // normalised to upper case
        Assert.Equal("Wheelchair access", saved.AdditionalRequirements); // trimmed
        Assert.Equal("Riley Green", result.Value!.RequesterName);
        Assert.Equal("Staffordshire", result.Value.RegionName);
    }

    [Fact]
    public async Task Create_with_unknown_building_is_invalid()
    {
        var dto = _t.ValidRequest() with { BuildingId = 999 };
        var result = await Service().CreateAsync(_t.RequesterId, dto);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains("buildingId", result.Errors!.Keys);
        Assert.Empty(_t.Db.Requests);
    }

    // ---------- Viewing ----------

    [Fact]
    public async Task My_requests_only_shows_the_users_own_requests()
    {
        await CreateRequestAsync();
        await Service().CreateAsync(_t.OtherRequesterId, _t.ValidRequest());

        var mine = await Service().GetMineAsync(_t.RequesterId);

        Assert.Single(mine);
        Assert.Equal("Riley Green", mine[0].RequesterName);
    }

    [Fact]
    public async Task Requester_cannot_view_another_users_request()
    {
        var id = await CreateRequestAsync();
        var result = await Service().GetByIdAsync(id, _t.OtherRequesterId, isAdmin: false);
        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Admin_can_view_any_request()
    {
        var id = await CreateRequestAsync();
        var result = await Service().GetByIdAsync(id, _t.AdminId, isAdmin: true);
        Assert.Equal(ResultStatus.Ok, result.Status);
    }

    [Fact]
    public async Task Admin_list_can_be_filtered_by_status()
    {
        var first = await CreateRequestAsync();
        await CreateRequestAsync();
        await Service().DecideAsync(first, _t.AdminId, new DecisionDto("Accept", null));

        var submitted = await Service().GetAllAsync("Submitted");
        var all = await Service().GetAllAsync(null);

        Assert.Single(submitted);
        Assert.Equal(2, all.Count);
    }

    // ---------- Deciding ----------

    [Fact]
    public async Task Accepting_updates_status_records_admin_and_sends_email()
    {
        var id = await CreateRequestAsync();

        var result = await Service().DecideAsync(id, _t.AdminId, new DecisionDto("Accept", "Room booked"));

        Assert.Equal(ResultStatus.Ok, result.Status);
        Assert.Equal("Accepted", result.Value!.Status);
        Assert.Equal("Pat Jones", result.Value.DecidedByName);

        var email = Assert.Single(_email.Sent);
        Assert.Equal("riley.green@example.nhs.uk", email.To);
        Assert.Contains("accepted", email.Subject);
        Assert.Contains("Room booked", email.Body);
    }

    [Fact]
    public async Task Rejecting_without_a_reason_is_invalid()
    {
        var id = await CreateRequestAsync();
        var result = await Service().DecideAsync(id, _t.AdminId, new DecisionDto("Reject", "  "));

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Contains("notes", result.Errors!.Keys);
        Assert.Empty(_email.Sent);
    }

    [Fact]
    public async Task Unknown_decision_value_is_invalid()
    {
        var id = await CreateRequestAsync();
        var result = await Service().DecideAsync(id, _t.AdminId, new DecisionDto("Maybe", null));
        Assert.Equal(ResultStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task A_request_cannot_be_decided_twice()
    {
        var id = await CreateRequestAsync();
        await Service().DecideAsync(id, _t.AdminId, new DecisionDto("Accept", null));

        var second = await Service().DecideAsync(id, _t.AdminId, new DecisionDto("Reject", "Changed mind"));

        Assert.Equal(ResultStatus.Conflict, second.Status);
        Assert.Single(_email.Sent);
    }

    [Fact]
    public async Task Deciding_a_missing_request_returns_not_found()
    {
        var result = await Service().DecideAsync(999, _t.AdminId, new DecisionDto("Accept", null));
        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Email_failure_does_not_undo_the_decision()
    {
        var id = await CreateRequestAsync();

        var result = await Service(new FailingEmailSender())
            .DecideAsync(id, _t.AdminId, new DecisionDto("Reject", "No rooms free"));

        Assert.Equal(ResultStatus.Ok, result.Status);
        _t.Db.ChangeTracker.Clear();
        var saved = await _t.Db.Requests.SingleAsync();
        Assert.Equal(RequestStatus.Rejected, saved.Status);
    }

    public void Dispose() => _t.Dispose();
}
