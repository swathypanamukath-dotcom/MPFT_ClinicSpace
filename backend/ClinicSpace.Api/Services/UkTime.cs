namespace ClinicSpace.Api.Services;

/// <summary>
/// All Trust sites are in England, so requested start/end times are treated as
/// UK local wall-clock times (GMT/BST). Audit timestamps are stored in UTC.
/// </summary>
public static class UkTime
{
    private static readonly TimeZoneInfo Zone = FindZone();

    public static DateTime Now(TimeProvider time) =>
        TimeZoneInfo.ConvertTime(time.GetUtcNow(), Zone).DateTime;

    private static TimeZoneInfo FindZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/London"); }       // IANA id
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time"); } // Windows id
    }
}
