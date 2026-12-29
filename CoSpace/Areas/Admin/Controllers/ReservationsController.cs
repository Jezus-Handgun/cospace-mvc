using CoSpace.Data;
using CoSpace.Models;
using CoSpace.Services;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Rezerwacje w panelu administratora: lista z filtrami, szczegóły, decyzje, kalendarz, kolejka (SPA).</summary>
public class ReservationsController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationDecisionService _decisions;

    public ReservationsController(ApplicationDbContext db, ReservationDecisionService decisions)
    {
        _db = db;
        _decisions = decisions;
    }

    // GET /Admin/Reservations?status=Pending&roomId=1&q=kowalski&from=...&to=...&page=2
    public async Task<IActionResult> Index(AdminReservationFilter filter)
    {
        var query = _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.User)
            .AsQueryable();

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);
        if (filter.RoomId.HasValue)
            query = query.Where(r => r.RoomId == filter.RoomId.Value);
        if (filter.From.HasValue)
            query = query.Where(r => r.Start >= filter.From.Value.Date);
        if (filter.To.HasValue)
        {
            var to = filter.To.Value.Date.AddDays(1);
            query = query.Where(r => r.Start < to);
        }
        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim().ToLower();
            query = query.Where(r => r.Title.ToLower().Contains(q)
                                     || r.User!.Email!.ToLower().Contains(q)
                                     || r.User.LastName.ToLower().Contains(q)
                                     || r.User.FirstName.ToLower().Contains(q));
        }

        filter.TotalCount = await query.CountAsync();
        filter.Page = Math.Clamp(filter.Page, 1, filter.TotalPages);
        filter.Items = await query
            .OrderByDescending(r => r.Start)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();
        filter.Rooms = await _db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

        return View(filter);
    }

    public async Task<IActionResult> Details(int id)
    {
        var reservation = await _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (reservation is null)
            return NotFound();

        // Inne aktywne rezerwacje tej sali w tym samym czasie
        ViewBag.Conflicts = await _db.Reservations.AsNoTracking()
            .Include(r => r.User)
            .Where(r => r.Id != id && r.RoomId == reservation.RoomId
                        && r.Start < reservation.End && reservation.Start < r.End
                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .ToListAsync();

        ViewBag.UserHistory = await _db.Reservations.CountAsync(r => r.UserId == reservation.UserId);

        return View(reservation);
    }

    [HttpPost]
    public async Task<IActionResult> Approve(DecisionViewModel vm, string? returnUrl) =>
        Finish(await _decisions.ApproveAsync(vm.Id, vm.Comment), vm.Id, returnUrl);

    [HttpPost]
    public async Task<IActionResult> Reject(DecisionViewModel vm, string? returnUrl) =>
        Finish(await _decisions.RejectAsync(vm.Id, vm.Comment), vm.Id, returnUrl);

    [HttpPost]
    public async Task<IActionResult> Cancel(DecisionViewModel vm, string? returnUrl) =>
        Finish(await _decisions.CancelAsync(vm.Id, vm.Comment), vm.Id, returnUrl);

    /// <summary>Widok SPA – kolejka zatwierdzeń obsługiwana przez fetch() i API.</summary>
    public IActionResult Queue() => View();

    /// <summary>Kalendarz wszystkich rezerwacji (FullCalendar).</summary>
    public async Task<IActionResult> Calendar()
    {
        ViewBag.Rooms = await _db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync();
        return View();
    }

    private IActionResult Finish(DecisionResult result, int id, string? returnUrl)
    {
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectBack(returnUrl, nameof(Details), new { id });
    }
}
