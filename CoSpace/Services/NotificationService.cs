using System.Net;
using CoSpace.Data;
using CoSpace.Infrastructure;
using CoSpace.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CoSpace.Services;

/// <summary>
/// Składa treść powiadomień e-mail dla zdarzeń związanych z rezerwacjami.
/// </summary>
public class NotificationService
{
    private readonly IEmailService _email;
    private readonly ApplicationDbContext _db;
    private readonly EmailSettings _settings;

    public NotificationService(IEmailService email, ApplicationDbContext db, IOptions<EmailSettings> settings)
    {
        _email = email;
        _db = db;
        _settings = settings.Value;
    }

    public async Task ReservationCreatedAsync(int reservationId)
    {
        var r = await LoadAsync(reservationId);
        if (r?.User?.Email is null) return;

        await _email.SendAsync(r.User.Email,
            $"Przyjęliśmy rezerwację #{r.Id} – {r.Room!.Name}",
            Layout("Dziękujemy za rezerwację!",
                $"<p>Cześć {E(r.User.FirstName)},</p>" +
                "<p>Twoja rezerwacja została zapisana i <strong>czeka na zatwierdzenie</strong> przez administratora. " +
                "Damy Ci znać e-mailem, gdy zmieni się jej status.</p>" +
                Details(r) +
                Button("Zobacz moje rezerwacje", "/Reservations")));

        await _email.SendAsync(_settings.AdminAddress,
            $"[Admin] Nowa rezerwacja #{r.Id} do zatwierdzenia",
            Layout("Nowa rezerwacja czeka na decyzję",
                $"<p>Użytkownik <strong>{E(r.User.FullName)}</strong> ({E(r.User.Email)}) zarezerwował salę.</p>" +
                Details(r) +
                Button("Przejdź do kolejki zatwierdzeń", "/Admin/Reservations/Queue")));
    }

    public async Task ReservationStatusChangedAsync(int reservationId)
    {
        var r = await LoadAsync(reservationId);
        if (r?.User?.Email is null) return;

        var (title, intro) = r.Status switch
        {
            ReservationStatus.Approved => ("Rezerwacja zatwierdzona ✔",
                "<p>Mamy dobrą wiadomość – Twoja rezerwacja została <strong style=\"color:#059669\">zatwierdzona</strong>. Do zobaczenia!</p>"),
            ReservationStatus.Rejected => ("Rezerwacja odrzucona",
                "<p>Niestety Twoja rezerwacja została <strong style=\"color:#dc2626\">odrzucona</strong>. Możesz wybrać inny termin.</p>"),
            ReservationStatus.Cancelled => ("Rezerwacja anulowana",
                "<p>Rezerwacja została <strong>anulowana</strong> przez administratora.</p>"),
            _ => ("Zmiana statusu rezerwacji", $"<p>Nowy status rezerwacji: <strong>{r.Status.DisplayName()}</strong>.</p>")
        };

        var comment = string.IsNullOrWhiteSpace(r.AdminComment)
            ? string.Empty
            : $"<p style=\"background:#f1f5f9;border-left:4px solid #6366f1;padding:10px 14px\"><em>Komentarz administratora:</em><br>{E(r.AdminComment)}</p>";

        await _email.SendAsync(r.User.Email,
            $"{title} – rezerwacja #{r.Id}",
            Layout(title, $"<p>Cześć {E(r.User.FirstName)},</p>{intro}{comment}{Details(r)}{Button("Moje rezerwacje", "/Reservations")}"));
    }

    public async Task ReservationUpdatedAsync(int reservationId, bool needsApproval)
    {
        var r = await LoadAsync(reservationId);
        if (r?.User?.Email is null) return;

        var info = needsApproval
            ? "<p>Zmieniłeś termin, dlatego rezerwacja <strong>ponownie czeka na zatwierdzenie</strong>.</p>"
            : "<p>Zapisaliśmy zmiany w Twojej rezerwacji. Status się nie zmienił.</p>";

        await _email.SendAsync(r.User.Email,
            $"Zmiany w rezerwacji #{r.Id} zapisane",
            Layout("Rezerwacja zaktualizowana", $"<p>Cześć {E(r.User.FirstName)},</p>{info}{Details(r)}"));

        if (needsApproval)
        {
            await _email.SendAsync(_settings.AdminAddress,
                $"[Admin] Rezerwacja #{r.Id} zmieniona – wymaga ponownego zatwierdzenia",
                Layout("Zmieniony termin rezerwacji",
                    $"<p>Użytkownik <strong>{E(r.User.FullName)}</strong> zmienił termin rezerwacji.</p>{Details(r)}" +
                    Button("Przejdź do kolejki zatwierdzeń", "/Admin/Reservations/Queue")));
        }
    }

    public async Task ReservationCancelledByUserAsync(int reservationId)
    {
        var r = await LoadAsync(reservationId);
        if (r?.User?.Email is null) return;

        await _email.SendAsync(r.User.Email,
            $"Anulowano rezerwację #{r.Id}",
            Layout("Rezerwacja anulowana",
                $"<p>Cześć {E(r.User.FirstName)},</p><p>Potwierdzamy anulowanie rezerwacji. Termin został zwolniony.</p>{Details(r)}"));
    }

    // ---------- pomocnicze ----------

    private Task<Reservation?> LoadAsync(int id) =>
        _db.Reservations
            .Include(r => r.Room)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);

    private static string E(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    private static string Details(Reservation r)
    {
        var rows = new List<(string, string)>
        {
            ("Numer", $"#{r.Id}"),
            ("Sala", E(r.Room?.Name)),
            ("Lokalizacja", E(r.Room?.Location)),
            ("Termin", E(Format.Range(r.Start, r.End))),
            ("Czas", E(Format.HoursText(r.Hours))),
            ("Liczba osób", r.Attendees.ToString()),
            ("Cel", E(r.Title)),
            ("Koszt", E(r.TotalPrice.Money())),
            ("Status", E(r.Status.DisplayName()))
        };
        var html = string.Concat(rows.Select(x =>
            $"<tr><td style=\"padding:6px 12px 6px 0;color:#64748b;white-space:nowrap\">{x.Item1}</td>" +
            $"<td style=\"padding:6px 0;font-weight:600;color:#0f172a\">{x.Item2}</td></tr>"));
        return $"<table style=\"border-collapse:collapse;margin:16px 0;font-size:14px\">{html}</table>";
    }

    private string Button(string text, string path) =>
        $"<p style=\"margin:24px 0\"><a href=\"{_settings.AppBaseUrl.TrimEnd('/')}{path}\" " +
        "style=\"background:#4f46e5;color:#fff;text-decoration:none;padding:12px 20px;border-radius:8px;font-weight:600;display:inline-block\">" +
        $"{E(text)}</a></p>";

    private static string Layout(string title, string content) =>
        "<!DOCTYPE html><html lang=\"pl\"><head><meta charset=\"utf-8\"></head>" +
        "<body style=\"margin:0;background:#f1f5f9;font-family:Segoe UI,Arial,sans-serif;color:#334155\">" +
        "<div style=\"max-width:600px;margin:0 auto;padding:24px\">" +
        "<div style=\"background:linear-gradient(135deg,#4f46e5,#0ea5e9);border-radius:12px 12px 0 0;padding:20px 28px;color:#fff\">" +
        "<div style=\"font-size:22px;font-weight:700\">CoSpace</div>" +
        "<div style=\"opacity:.85;font-size:13px\">Sale konferencyjne i coworking</div></div>" +
        "<div style=\"background:#fff;border-radius:0 0 12px 12px;padding:28px;line-height:1.55\">" +
        $"<h2 style=\"margin-top:0;color:#0f172a;font-size:20px\">{E(title)}</h2>{content}" +
        "</div><p style=\"text-align:center;font-size:12px;color:#94a3b8;margin-top:16px\">" +
        "Wiadomość wygenerowana automatycznie przez system rezerwacji CoSpace.</p></div></body></html>";
}
