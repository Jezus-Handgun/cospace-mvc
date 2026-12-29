using CoSpace.Data;
using CoSpace.Models;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Services;

public record DecisionResult(bool Success, string Message, int StatusCode = 200);

/// <summary>
/// Decyzje administratora: zatwierdzanie, odrzucanie i anulowanie rezerwacji.
/// Wspólne dla panelu MVC i API (widok SPA).
/// </summary>
public class ReservationDecisionService
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationService _reservations;
    private readonly NotificationService _notifications;

    public ReservationDecisionService(ApplicationDbContext db, ReservationService reservations,
        NotificationService notifications)
    {
        _db = db;
        _reservations = reservations;
        _notifications = notifications;
    }

    public async Task<DecisionResult> ApproveAsync(int id, string? comment)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new(false, "Nie znaleziono rezerwacji.", 404);
        if (r.Status != ReservationStatus.Pending)
            return new(false, "Zatwierdzić można tylko rezerwację oczekującą.", 400);
        if (r.Start <= DateTime.Now)
            return new(false, "Termin tej rezerwacji już minął.", 400);
        if (await _reservations.HasApprovedConflictAsync(r))
            return new(false, "W tym czasie sala ma już inną zatwierdzoną rezerwację.", 409);

        r.Status = ReservationStatus.Approved;
        r.AdminComment = Clean(comment);
        r.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        await _notifications.ReservationStatusChangedAsync(r.Id);
        return new(true, $"Rezerwacja #{r.Id} została zatwierdzona.");
    }

    public async Task<DecisionResult> RejectAsync(int id, string? comment)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new(false, "Nie znaleziono rezerwacji.", 404);
        if (r.Status != ReservationStatus.Pending)
            return new(false, "Odrzucić można tylko rezerwację oczekującą.", 400);

        r.Status = ReservationStatus.Rejected;
        r.AdminComment = Clean(comment);
        r.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        await _notifications.ReservationStatusChangedAsync(r.Id);
        return new(true, $"Rezerwacja #{r.Id} została odrzucona.");
    }

    public async Task<DecisionResult> CancelAsync(int id, string? comment)
    {
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return new(false, "Nie znaleziono rezerwacji.", 404);
        if (r.Status is not (ReservationStatus.Pending or ReservationStatus.Approved))
            return new(false, "Ta rezerwacja nie jest aktywna.", 400);
        if (r.End <= DateTime.Now)
            return new(false, "Nie można anulować rezerwacji, która już się odbyła.", 400);

        r.Status = ReservationStatus.Cancelled;
        r.AdminComment = Clean(comment);
        r.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        await _notifications.ReservationStatusChangedAsync(r.Id);
        return new(true, $"Rezerwacja #{r.Id} została anulowana.");
    }

    private static string? Clean(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment)) return null;
        comment = comment.Trim();
        return comment.Length > 500 ? comment[..500] : comment;
    }
}
