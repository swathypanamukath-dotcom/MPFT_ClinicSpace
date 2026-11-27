using ClinicSpace.Api.Contracts;
using ClinicSpace.Api.Data;
using ClinicSpace.Api.Domain;
using ClinicSpace.Api.Email;
using ClinicSpace.Api.Validation;
using Microsoft.EntityFrameworkCore;

namespace ClinicSpace.Api.Services;

/// <summary>
/// Business rules for clinical space requests. Has no knowledge of HTTP,
/// so it can be tested directly.
/// </summary>
public class RequestService(AppDbContext db, IEmailSender emailSender, TimeProvider time, ILogger<RequestService> logger)
{
    public async Task<ServiceResult<RequestDetailDto>> CreateAsync(int requesterId, CreateRequestDto dto)
    {
        var errors = RequestValidator.Validate(dto, UkTime.Now(time));

        if (dto.BuildingId is > 0 && !await db.Buildings.AnyAsync(b => b.Id == dto.BuildingId))
            errors["buildingId"] = ["Select a valid building."];

        if (errors.Count > 0)
            return ServiceResult<RequestDetailDto>.Invalid(errors);

        var now = time.GetUtcNow().UtcDateTime;
        var request = new ClinicalSpaceRequest
        {
            RequesterId = requesterId,
            CostCode = dto.CostCode!.Trim().ToUpperInvariant(),
            BudgetHolderName = dto.BudgetHolderName!.Trim(),
            BudgetHolderEmail = dto.BudgetHolderEmail!.Trim(),
            BuildingId = dto.BuildingId!.Value,
            StartDateTime = dto.StartDateTime!.Value,
            EndDateTime = dto.EndDateTime!.Value,
            SinkRequired = dto.SinkRequired!.Value,
            ClinicalCouchRequired = dto.ClinicalCouchRequired!.Value,
            AdditionalRequirements = string.IsNullOrWhiteSpace(dto.AdditionalRequirements)
                ? null : dto.AdditionalRequirements.Trim(),
            TermsAcceptedAtUtc = now,
            Status = RequestStatus.Submitted,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        db.Requests.Add(request);
        await db.SaveChangesAsync();
        logger.LogInformation("Request {RequestId} submitted by user {UserId}", request.Id, requesterId);

        return ServiceResult<RequestDetailDto>.Ok((await GetDetailAsync(request.Id))!);
    }

    public async Task<List<RequestSummaryDto>> GetMineAsync(int requesterId) =>
        await ProjectSummaries(db.Requests.Where(r => r.RequesterId == requesterId)).ToListAsync();

    /// <summary>Admin list, optionally filtered by status. Newest first.</summary>
    public async Task<List<RequestSummaryDto>> GetAllAsync(string? status)
    {
        var query = db.Requests.AsQueryable();
        if (Enum.TryParse<RequestStatus>(status, ignoreCase: true, out var s))
            query = query.Where(r => r.Status == s);

        return await ProjectSummaries(query).ToListAsync();
    }

    /// <summary>
    /// Requesters can only see their own requests; admins can see all.
    /// Someone else's request returns NotFound rather than Forbidden,
    /// so the API does not reveal which request ids exist.
    /// </summary>
    public async Task<ServiceResult<RequestDetailDto>> GetByIdAsync(int id, int userId, bool isAdmin)
    {
        var allowed = await db.Requests.AnyAsync(r => r.Id == id && (isAdmin || r.RequesterId == userId));
        if (!allowed) return ServiceResult<RequestDetailDto>.NotFound();
        return ServiceResult<RequestDetailDto>.Ok((await GetDetailAsync(id))!);
    }

    public async Task<ServiceResult<RequestDetailDto>> DecideAsync(int id, int adminId, DecisionDto dto)
    {
        var errors = new Dictionary<string, string[]>();
        RequestStatus newStatus = default;

        if (string.Equals(dto.Decision, "Accept", StringComparison.OrdinalIgnoreCase))
            newStatus = RequestStatus.Accepted;
        else if (string.Equals(dto.Decision, "Reject", StringComparison.OrdinalIgnoreCase))
            newStatus = RequestStatus.Rejected;
        else
            errors["decision"] = ["Decision must be Accept or Reject."];

        var notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        if (newStatus == RequestStatus.Rejected && notes is null)
            errors["notes"] = ["Give a reason so the requester knows why the request was rejected."];
        if (notes?.Length > RequestValidator.MaxAdditional)
            errors["notes"] = [$"Comments must be {RequestValidator.MaxAdditional} characters or fewer."];

        if (errors.Count > 0)
            return ServiceResult<RequestDetailDto>.Invalid(errors);

        if (!await db.Requests.AnyAsync(r => r.Id == id))
            return ServiceResult<RequestDetailDto>.NotFound();

        // Single conditional UPDATE: only changes the row if it is still Submitted.
        // If two admins decide at the same moment, only the first succeeds.
        var now = time.GetUtcNow().UtcDateTime;
        var updated = await db.Requests
            .Where(r => r.Id == id && r.Status == RequestStatus.Submitted)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, newStatus)
                .SetProperty(r => r.DecidedById, (int?)adminId)
                .SetProperty(r => r.DecidedAtUtc, (DateTime?)now)
                .SetProperty(r => r.DecisionNotes, notes)
                .SetProperty(r => r.UpdatedAtUtc, now));

        if (updated == 0)
            return ServiceResult<RequestDetailDto>.Conflict("This request has already been accepted or rejected.");

        logger.LogInformation("Request {RequestId} {Status} by admin {AdminId}", id, newStatus, adminId);
        var detail = (await GetDetailAsync(id))!;

        // The decision is already saved. If the email fails, log it rather than
        // reporting the whole action as failed: the status in My Requests is still correct.
        try
        {
            await emailSender.SendAsync(DecisionEmail.Build(detail));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Decision email for request {RequestId} could not be sent", id);
        }

        return ServiceResult<RequestDetailDto>.Ok(detail);
    }

    private Task<RequestDetailDto?> GetDetailAsync(int id) =>
        db.Requests.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new RequestDetailDto(
                r.Id,
                r.Requester.FullName,
                r.Requester.Email,
                r.CostCode,
                r.BudgetHolderName,
                r.BudgetHolderEmail,
                r.Building.Site.Region.Name,
                r.Building.Site.Name,
                r.Building.Name,
                r.StartDateTime,
                r.EndDateTime,
                r.SinkRequired,
                r.ClinicalCouchRequired,
                r.AdditionalRequirements,
                r.TermsAcceptedAtUtc,
                r.Status.ToString(),
                r.DecidedBy != null ? r.DecidedBy.FullName : null,
                r.DecidedAtUtc,
                r.DecisionNotes,
                r.CreatedAtUtc,
                r.UpdatedAtUtc))
            .SingleOrDefaultAsync();

    // Newest first. Ordering is applied before projecting, because EF Core
    // cannot translate an OrderBy on a record created through its constructor.
    private static IQueryable<RequestSummaryDto> ProjectSummaries(IQueryable<ClinicalSpaceRequest> query) =>
        query.AsNoTracking().OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id).Select(r => new RequestSummaryDto(
            r.Id,
            r.Requester.FullName,
            r.Building.Site.Region.Name,
            r.Building.Site.Name,
            r.Building.Name,
            r.StartDateTime,
            r.EndDateTime,
            r.Status.ToString(),
            r.CreatedAtUtc));
}
