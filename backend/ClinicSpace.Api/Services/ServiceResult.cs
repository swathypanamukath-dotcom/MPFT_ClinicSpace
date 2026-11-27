namespace ClinicSpace.Api.Services;

public enum ResultStatus
{
    Ok,
    NotFound,
    Invalid,
    Conflict
}

/// <summary>
/// Outcome of a business operation. Services return this instead of HTTP results,
/// so the business rules can be unit tested without a web server.
/// The endpoints translate it into HTTP status codes.
/// </summary>
public record ServiceResult<T>(
    ResultStatus Status,
    T? Value = default,
    IDictionary<string, string[]>? Errors = null,
    string? Message = null)
{
    public static ServiceResult<T> Ok(T value) => new(ResultStatus.Ok, value);
    public static ServiceResult<T> NotFound() => new(ResultStatus.NotFound);
    public static ServiceResult<T> Invalid(IDictionary<string, string[]> errors) => new(ResultStatus.Invalid, Errors: errors);
    public static ServiceResult<T> Conflict(string message) => new(ResultStatus.Conflict, Message: message);
}
