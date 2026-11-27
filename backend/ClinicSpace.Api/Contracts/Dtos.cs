namespace ClinicSpace.Api.Contracts;

// Shapes of the JSON sent to and from the API.
// Kept separate from the database entities so the database can change
// without breaking the front end, and so internal fields (e.g. PasswordHash) never leak.

public record LoginRequest(string? Email, string? Password);

public record CurrentUserDto(int Id, string FullName, string Email, string Role);

/// <summary>
/// Request form. Fields are nullable so that "not filled in" can be told apart
/// from a default value (e.g. Sink must be an explicit Yes or No, not false by default).
/// </summary>
public record CreateRequestDto(
    string? CostCode,
    string? BudgetHolderName,
    string? BudgetHolderEmail,
    int? BuildingId,
    DateTime? StartDateTime,
    DateTime? EndDateTime,
    bool? SinkRequired,
    bool? ClinicalCouchRequired,
    string? AdditionalRequirements,
    bool TermsAccepted);

public record DecisionDto(string? Decision, string? Notes);

public record RequestSummaryDto(
    int Id,
    string RequesterName,
    string RegionName,
    string SiteName,
    string BuildingName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    string Status,
    DateTime CreatedAtUtc);

public record RequestDetailDto(
    int Id,
    string RequesterName,
    string RequesterEmail,
    string CostCode,
    string BudgetHolderName,
    string BudgetHolderEmail,
    string RegionName,
    string SiteName,
    string BuildingName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    bool SinkRequired,
    bool ClinicalCouchRequired,
    string? AdditionalRequirements,
    DateTime TermsAcceptedAtUtc,
    string Status,
    string? DecidedByName,
    DateTime? DecidedAtUtc,
    string? DecisionNotes,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
