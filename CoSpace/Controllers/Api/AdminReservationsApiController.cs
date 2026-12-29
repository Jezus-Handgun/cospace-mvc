using CoSpace.Data;
using CoSpace.Models;
using CoSpace.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers.Api;

/// <summary>API panelu administratora – używane przez widok SPA "Kolejka zatwierdzeń".</summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = Roles.Admin)]
public class AdminReservationsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationDecisionService _decisions;

    public AdminReservationsApiController(ApplicationDbContext db, ReservationDecisionService decisions)
    {
        _db = db;
        _decisions = decisions;
    }

    // GET /api/admin/reservations?status=Pending&upcoming=true
    [HttpGet("reservations")]
    public async Task<IEnumerable<ReservationDto>> GetReservations([FromQuery] ReservationStatus? status,
        [FromQuery] bool upcoming = true)
    {
        var now = DateTime.Now;
        var query = _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.User)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);
        if (upcoming)
            query = query.Where(r => r.End > now);

        var items = await query.OrderBy(r => r.Start).Take(200).ToListAsync();

        // Konflikt = w tym samym czasie sala ma już zatwierdzoną rezerwację.
        var approved = await _db.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Approved && r.End > now)
            .Select(r => new { r.Id, r.RoomId, r.Start, r.End })
            .ToListAsync();

        return items.Select(r => ReservationDto.From(r,
            r.Status == ReservationStatus.Pending &&
            approved.Any(a => a.Id != r.Id && a.RoomId == r.RoomId && a.Start < r.End && r.Start < a.End)));
    }

    // POST /api/admin/reservations/5/approve   { "comment": "..." }
    [HttpPost("reservations/{id:int}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] DecisionRequest? body) =>
        ToResult(await _decisions.ApproveAsync(id, body?.Comment));

    // POST /api/admin/reservations/5/reject   { "comment": "..." }
    [HttpPost("reservations/{id:int}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] DecisionRequest? body) =>
        ToResult(await _decisions.RejectAsync(id, body?.Comment));

    // GET /api/admin/stats – liczniki do odświeżania panelu bez przeładowania
    [HttpGet("stats")]
    public async Task<object> Stats()
    {
        var now = DateTime.Now;
        var today = DateTime.Today;
        return new
        {
            pending = await _db.Reservations.CountAsync(r => r.Status == ReservationStatus.Pending && r.End > now),
            active = await _db.Reservations.CountAsync(r => r.End > now
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)),
            today = await _db.Reservations.CountAsync(r => r.Start >= today && r.Start < today.AddDays(1)
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)),
            generatedAt = now.ToString("HH:mm:ss")
        };
    }

    private IActionResult ToResult(DecisionResult result) =>
        result.Success
            ? Ok(new { message = result.Message })
            : StatusCode(result.StatusCode, new { message = result.Message });
}
