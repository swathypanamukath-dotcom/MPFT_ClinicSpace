using System.Net;
using System.Net.Mail;
using System.Text;
using ClinicSpace.Api.Contracts;
using Microsoft.Extensions.Options;

namespace ClinicSpace.Api.Email;

public record EmailMessage(string To, string Subject, string Body);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}

public class EmailOptions
{
    public const string Section = "Email";

    /// <summary>"File" (development default) or "Smtp".</summary>
    public string Mode { get; set; } = "File";
    public string From { get; set; } = "clinicspace@example.nhs.uk";
    public string FileDirectory { get; set; } = "sent-emails";
    public SmtpSettings Smtp { get; set; } = new();

    public class SmtpSettings
    {
        public string Host { get; set; } = "localhost";
        public int Port { get; set; } = 25;
        public bool EnableSsl { get; set; }
        public string? Username { get; set; }
        public string? Password { get; set; }
    }
}

/// <summary>Builds the text of the decision email. Kept separate so it can be unit tested.</summary>
public static class DecisionEmail
{
    public static EmailMessage Build(RequestDetailDto r)
    {
        var outcome = r.Status.ToLowerInvariant();
        var body = new StringBuilder()
            .AppendLine($"Dear {r.RequesterName},")
            .AppendLine()
            .AppendLine($"Your clinical space request #{r.Id} has been {outcome}.")
            .AppendLine()
            .AppendLine($"Location: {r.BuildingName}, {r.SiteName}, {r.RegionName}")
            .AppendLine($"From:     {r.StartDateTime:dddd d MMMM yyyy, HH:mm}")
            .AppendLine($"To:       {r.EndDateTime:dddd d MMMM yyyy, HH:mm}")
            .AppendLine($"Cost code: {r.CostCode}");

        if (!string.IsNullOrWhiteSpace(r.DecisionNotes))
            body.AppendLine().AppendLine($"Comments from the administrator: {r.DecisionNotes}");

        body.AppendLine()
            .AppendLine("You can view the request in MPFT Clinic Space under My Requests.")
            .AppendLine()
            .AppendLine("This is an automated message. Please do not reply.");

        return new EmailMessage(r.RequesterEmail, $"Clinical space request #{r.Id} {outcome}", body.ToString());
    }
}

/// <summary>
/// Development sender: writes each email as an .eml file (opens in Outlook or any mail app)
/// and logs where it was saved. No mail server needed.
/// </summary>
public class FileEmailSender(IOptions<EmailOptions> options, IWebHostEnvironment env, ILogger<FileEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var o = options.Value;
        var folder = Path.Combine(env.ContentRootPath, o.FileDirectory);
        Directory.CreateDirectory(folder);

        var safeTo = string.Concat(message.To.Split(Path.GetInvalidFileNameChars()));
        var path = Path.Combine(folder, $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}_{safeTo}.eml");

        var eml = new StringBuilder()
            .AppendLine($"From: {o.From}")
            .AppendLine($"To: {message.To}")
            .AppendLine($"Subject: {message.Subject}")
            .AppendLine($"Date: {DateTimeOffset.UtcNow:r}")
            .AppendLine("MIME-Version: 1.0")
            .AppendLine("Content-Type: text/plain; charset=utf-8")
            .AppendLine()
            .Append(message.Body)
            .ToString();

        await File.WriteAllTextAsync(path, eml, ct);
        logger.LogInformation("Email to {To} ('{Subject}') saved to {Path}", message.To, message.Subject, path);
    }
}

/// <summary>Sends through an SMTP server (e.g. smtp4dev locally, or the Trust relay in a live setting).</summary>
public class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        var o = options.Value;
        using var client = new SmtpClient(o.Smtp.Host, o.Smtp.Port) { EnableSsl = o.Smtp.EnableSsl };
        if (!string.IsNullOrEmpty(o.Smtp.Username))
            client.Credentials = new NetworkCredential(o.Smtp.Username, o.Smtp.Password);

        using var mail = new MailMessage(o.From, message.To, message.Subject, message.Body);
        await client.SendMailAsync(mail, ct);
        logger.LogInformation("Email to {To} ('{Subject}') sent via SMTP {Host}:{Port}",
            message.To, message.Subject, o.Smtp.Host, o.Smtp.Port);
    }
}
