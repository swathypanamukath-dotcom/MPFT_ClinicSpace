using System.Net.Mail;
using System.Text.RegularExpressions;
using ClinicSpace.Api.Contracts;

namespace ClinicSpace.Api.Validation;

/// <summary>
/// Server-side validation for a new request. The React form checks the same rules
/// for a quick response, but the server is the one that must be trusted.
/// Error keys match the JSON field names so the front end can show each message
/// next to the right field.
/// </summary>
public static partial class RequestValidator
{
    public const int MaxCostCode = 20;
    public const int MaxName = 200;
    public const int MaxEmail = 256;
    public const int MaxAdditional = 1000;

    [GeneratedRegex("^[A-Za-z0-9-]+$")]
    private static partial Regex CostCodePattern();

    public static Dictionary<string, string[]> Validate(CreateRequestDto dto, DateTime ukNow)
    {
        var errors = new Dictionary<string, string[]>();
        void Add(string field, string message) => errors[field] = [message];

        // Budget details
        var costCode = dto.CostCode?.Trim();
        if (string.IsNullOrEmpty(costCode))
            Add("costCode", "Enter a cost code.");
        else if (costCode.Length > MaxCostCode)
            Add("costCode", $"Cost code must be {MaxCostCode} characters or fewer.");
        else if (!CostCodePattern().IsMatch(costCode))
            Add("costCode", "Cost code can only contain letters, numbers and hyphens.");

        var holderName = dto.BudgetHolderName?.Trim();
        if (string.IsNullOrEmpty(holderName))
            Add("budgetHolderName", "Enter the budget holder's name.");
        else if (holderName.Length > MaxName)
            Add("budgetHolderName", $"Name must be {MaxName} characters or fewer.");

        var holderEmail = dto.BudgetHolderEmail?.Trim();
        if (string.IsNullOrEmpty(holderEmail))
            Add("budgetHolderEmail", "Enter the budget holder's email address.");
        else if (holderEmail.Length > MaxEmail || !IsValidEmail(holderEmail))
            Add("budgetHolderEmail", "Enter a valid email address, like name@example.nhs.uk.");

        // Location (existence is checked against the database by the service)
        if (dto.BuildingId is null or <= 0)
            Add("buildingId", "Select a region, site and building.");

        // Dates
        if (dto.StartDateTime is null)
            Add("startDateTime", "Enter a start date and time.");
        else if (dto.StartDateTime <= ukNow)
            Add("startDateTime", "Start date and time must be in the future.");

        if (dto.EndDateTime is null)
            Add("endDateTime", "Enter an end date and time.");
        else if (dto.StartDateTime is not null && dto.EndDateTime <= dto.StartDateTime)
            Add("endDateTime", "End date and time must be after the start.");

        // Additional requirements: Yes/No must be an explicit choice
        if (dto.SinkRequired is null)
            Add("sinkRequired", "Select whether a sink is required.");
        if (dto.ClinicalCouchRequired is null)
            Add("clinicalCouchRequired", "Select whether a clinical couch is required.");
        if (dto.AdditionalRequirements?.Trim().Length > MaxAdditional)
            Add("additionalRequirements", $"Additional requirements must be {MaxAdditional} characters or fewer.");

        if (!dto.TermsAccepted)
            Add("termsAccepted", "You must accept the terms and conditions.");

        return errors;
    }

    private static bool IsValidEmail(string value) =>
        MailAddress.TryCreate(value, out var address)
        && address.Address == value
        && address.Host.Contains('.');
}
