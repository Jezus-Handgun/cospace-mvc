using System.Net;
using System.Net.Mail;
using System.Text;
using CoSpace.Data;
using CoSpace.Models;
using Microsoft.Extensions.Options;

namespace CoSpace.Services;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

/// <summary>
/// Wysyłka e-maili przez SMTP (System.Net.Mail). Gdy SMTP nie jest skonfigurowany,
/// wiadomości zapisywane są jako pliki .eml w folderze App_Data/mail.
/// Każda wiadomość trafia też do tabeli EmailLogs (podgląd w panelu admina).
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptions<EmailSettings> settings, ApplicationDbContext db,
        IWebHostEnvironment env, ILogger<SmtpEmailService> logger)
    {
        _settings = settings.Value;
        _db = db;
        _env = env;
        _logger = logger;
    }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        var log = new EmailLog { To = to, Subject = subject, HtmlBody = htmlBody, CreatedAt = DateTime.Now };

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(_settings.FromAddress, _settings.FromName, Encoding.UTF8),
                Subject = subject,
                SubjectEncoding = Encoding.UTF8,
                Body = htmlBody,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = true
            };
            message.To.Add(to);

            using var client = new SmtpClient();
            if (string.IsNullOrWhiteSpace(_settings.Smtp.Host))
            {
                var dir = Path.Combine(_env.ContentRootPath, _settings.PickupDirectory);
                Directory.CreateDirectory(dir);
                client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
                client.PickupDirectoryLocation = dir;
                log.Channel = "Pickup";
            }
            else
            {
                client.Host = _settings.Smtp.Host;
                client.Port = _settings.Smtp.Port;
                client.EnableSsl = _settings.Smtp.EnableSsl;
                if (!string.IsNullOrEmpty(_settings.Smtp.User))
                    client.Credentials = new NetworkCredential(_settings.Smtp.User, _settings.Smtp.Password);
                log.Channel = "SMTP";
            }

            await client.SendMailAsync(message, ct);
            log.Success = true;
            _logger.LogInformation("E-mail „{Subject}” wysłany do {To} ({Channel})", subject, to, log.Channel);
        }
        catch (Exception ex)
        {
            // Błąd wysyłki nie może przerwać rezerwacji – zapisujemy go w rejestrze.
            log.Success = false;
            log.Error = ex.Message.Length > 1000 ? ex.Message[..1000] : ex.Message;
            _logger.LogWarning(ex, "Nie udało się wysłać e-maila do {To}", to);
        }

        _db.EmailLogs.Add(log);
        await _db.SaveChangesAsync(ct);
    }
}
