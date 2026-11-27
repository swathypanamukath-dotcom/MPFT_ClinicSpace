namespace ClinicSpace.Api.Domain;

public enum UserRole
{
    Requester = 0,
    Admin = 1
}

public enum RequestStatus
{
    Submitted = 0,
    Accepted = 1,
    Rejected = 2
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";          // unique; used as the sign-in name
    public string PasswordHash { get; set; } = "";   // PBKDF2 hash, never the plain password
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public List<ClinicalSpaceRequest> Requests { get; set; } = new();
}

public class Region
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Site> Sites { get; set; } = new();
}

public class Site
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int RegionId { get; set; }
    public Region Region { get; set; } = null!;
    public List<Building> Buildings { get; set; } = new();
}

public class Building
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int SiteId { get; set; }
    public Site Site { get; set; } = null!;
}

public class ClinicalSpaceRequest
{
    public int Id { get; set; }

    // Who asked. Name and email are read from the User record, not typed in.
    public int RequesterId { get; set; }
    public User Requester { get; set; } = null!;

    // Budget details
    public string CostCode { get; set; } = "";
    public string BudgetHolderName { get; set; } = "";
    public string BudgetHolderEmail { get; set; } = "";

    // Location: only the building is stored. Site and region are reached
    // through it, so a request can never point at a mismatched site/region.
    public int BuildingId { get; set; }
    public Building Building { get; set; } = null!;

    public DateTime StartDateTime { get; set; }
    public DateTime EndDateTime { get; set; }

    // Additional requirements
    public bool SinkRequired { get; set; }
    public bool ClinicalCouchRequired { get; set; }
    public string? AdditionalRequirements { get; set; }

    public DateTime TermsAcceptedAtUtc { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Submitted;

    // Decision (filled when an admin accepts or rejects)
    public int? DecidedById { get; set; }
    public User? DecidedBy { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? DecisionNotes { get; set; }

    // Audit
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
