using CoSpace.Data;
using CoSpace.Models;
using CoSpace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers.Api;

/// <summary>API rezerwacji zalogowanego użytkownika.</summary>
[ApiController]
[Route("api/my/reservations")]
[Authorize]
public class MyReservationsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly NotificationService _notifications;

    public MyReservationsApiController(ApplicationDbContext db, UserManager<AppUser> userManager,
        NotificationService notifications)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
    }

    // GET /api/my/reservations?scope=upcoming|history|all
    [HttpGet]
    public async Task<IEnumerable<ReservationDto>> Get([FromQuery] string scope = "all")
    {
        var userId = _userManager.GetUserId(User);
        var items = await _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Where(r => r.UserId == userId)
            .OrderBy(r => r.Start)
            .ToListAsync();

        var now = DateTime.Now;
        var filtered = scope switch
        {
            "upcoming" => items.Where(r => r.End > now && r.IsActive),
            "history" => items.Where(r => r.End <= now || !r.IsActive).OrderByDescending(r => r.Start),
            _ => items.AsEnumerable()
        };
        return filtered.Select(r => ReservationDto.From(r));
    }

    // POST /api/my/reservations/5/cancel
    [HttpPost("{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = _userManager.GetUserId(User);
        var r = await _db.Reservations.FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (r is null)
            return NotFound(new { message = "Nie znaleziono rezerwacji." });
        if (!r.CanBeChangedByUser)
            return BadRequest(new { message = "Tej rezerwacji nie można już anulować." });

        r.Status = ReservationStatus.Cancelled;
        r.UpdatedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        await _notifications.ReservationCancelledByUserAsync(r.Id);

        return Ok(new { message = $"Rezerwacja #{r.Id} została anulowana." });
    }
}
