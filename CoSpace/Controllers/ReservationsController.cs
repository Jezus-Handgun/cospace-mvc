using CoSpace.Data;
using CoSpace.Models;
using CoSpace.Services;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers;

/// <summary>Rezerwacje zalogowanego użytkownika: CRUD (tworzenie, podgląd, edycja, anulowanie).</summary>
[Authorize]
public class ReservationsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly ReservationService _reservations;
    private readonly NotificationService _notifications;

    public ReservationsController(ApplicationDbContext db, UserManager<AppUser> userManager,
        ReservationService reservations, NotificationService notifications)
    {
        _db = db;
        _userManager = userManager;
        _reservations = reservations;
        _notifications = notifications;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    // GET /Reservations – "Moje rezerwacje"
    public async Task<IActionResult> Index()
    {
        var all = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Room)
            .Where(r => r.UserId == CurrentUserId)
            .OrderBy(r => r.Start)
            .ToListAsync();

        var now = DateTime.Now;
        var vm = new MyReservationsViewModel
        {
            Upcoming = all.Where(r => r.End > now && r.IsActive).ToList(),
            History = all.Where(r => r.End <= now || !r.IsActive).OrderByDescending(r => r.Start).ToList(),
            SpentTotal = all.Where(r => r.Status == ReservationStatus.Approved).Sum(r => r.TotalPrice),
            HoursTotal = all.Where(r => r.Status == ReservationStatus.Approved).Sum(r => r.Hours)
        };
        return View(vm);
    }

    // GET /Reservations/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var reservation = await _db.Reservations
            .AsNoTracking()
            .Include(r => r.Room).ThenInclude(r => r!.Amenities)
            .Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (reservation is null)
            return NotFound();
        if (reservation.UserId != CurrentUserId && !User.IsInRole(Roles.Admin))
            return Forbid();

        return View(reservation);
    }

    // GET /Reservations/Create?roomId=1&date=2026-12-10&start=09:00&end=11:00
    public async Task<IActionResult> Create(int? roomId, DateTime? date, string? start, string? end)
    {
        var vm = new ReservationFormViewModel
        {
            RoomId = roomId,
            Date = date?.Date ?? DateTime.Today,
            StartTime = start,
            EndTime = end,
            Attendees = 1
        };
        await FillFormAsync(vm);
        if (vm.RoomId is null && vm.Rooms.Count > 0)
            vm.RoomId = vm.Rooms[0].Id;
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ReservationFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var start = vm.StartDateTime;
            var end = vm.EndDateTime;
            var error = await _reservations.ValidateAsync(vm.RoomId!.Value, start, end, vm.Attendees!.Value);
            if (error is null)
            {
                var room = await _db.Rooms.FirstAsync(r => r.Id == vm.RoomId);
                var reservation = new Reservation
                {
                    RoomId = room.Id,
                    UserId = CurrentUserId,
                    Start = start,
                    End = end,
                    Attendees = vm.Attendees.Value,
                    Title = vm.Title.Trim(),
                    Notes = string.IsNullOrWhiteSpace(vm.Notes) ? null : vm.Notes.Trim(),
                    Status = ReservationStatus.Pending,
                    TotalPrice = ReservationService.CalculatePrice(room, start, end),
                    CreatedAt = DateTime.Now
                };
                _db.Reservations.Add(reservation);
                await _db.SaveChangesAsync();

                await _notifications.ReservationCreatedAsync(reservation.Id);

                TempData["Success"] = $"Rezerwacja #{reservation.Id} została zapisana i czeka na zatwierdzenie. Wysłaliśmy potwierdzenie e-mailem.";
                return RedirectToAction(nameof(Details), new { id = reservation.Id });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await FillFormAsync(vm);
        return View(vm);
    }

    // GET /Reservations/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var reservation = await FindOwnAsync(id);
        if (reservation is null)
            return NotFound();
        if (!reservation.CanBeChangedByUser)
        {
            TempData["Error"] = "Tej rezerwacji nie można już edytować.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var vm = new ReservationFormViewModel
        {
            Id = reservation.Id,
            RoomId = reservation.RoomId,
            Date = reservation.Start.Date,
            StartTime = reservation.Start.ToString("HH:mm"),
            EndTime = reservation.End.Date > reservation.Start.Date ? "24:00" : reservation.End.ToString("HH:mm"),
            Attendees = reservation.Attendees,
            Title = reservation.Title,
            Notes = reservation.Notes,
            CurrentStatus = reservation.Status
        };
        await FillFormAsync(vm);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ReservationFormViewModel vm)
    {
        var reservation = await FindOwnAsync(id);
        if (reservation is null)
            return NotFound();
        if (!reservation.CanBeChangedByUser)
        {
            TempData["Error"] = "Tej rezerwacji nie można już edytować.";
            return RedirectToAction(nameof(Details), new { id });
        }

        vm.Id = id;
        vm.CurrentStatus = reservation.Status;

        if (ModelState.IsValid)
        {
            var start = vm.StartDateTime;
            var end = vm.EndDateTime;
            var error = await _reservations.ValidateAsync(vm.RoomId!.Value, start, end, vm.Attendees!.Value, excludeReservationId: id);
            if (error is null)
            {
                var room = await _db.Rooms.FirstAsync(r => r.Id == vm.RoomId);
                var termChanged = reservation.RoomId != room.Id || reservation.Start != start || reservation.End != end;

                reservation.RoomId = room.Id;
                reservation.Start = start;
                reservation.End = end;
                reservation.Attendees = vm.Attendees.Value;
                reservation.Title = vm.Title.Trim();
                reservation.Notes = string.IsNullOrWhiteSpace(vm.Notes) ? null : vm.Notes.Trim();
                reservation.TotalPrice = ReservationService.CalculatePrice(room, start, end);
                reservation.UpdatedAt = DateTime.Now;
                if (termChanged)
                {
                    // Zmiana terminu lub sali wymaga ponownego zatwierdzenia.
                    reservation.Status = ReservationStatus.Pending;
                    reservation.AdminComment = null;
                }
                await _db.SaveChangesAsync();

                await _notifications.ReservationUpdatedAsync(reservation.Id, termChanged);

                TempData["Success"] = termChanged
                    ? "Zmiany zapisane. Termin się zmienił, więc rezerwacja ponownie czeka na zatwierdzenie."
                    : "Zmiany w rezerwacji zostały zapisane.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await FillFormAsync(vm);
        return View(vm);
    }

    // POST /Reservations/Cancel/5
    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var reservation = await FindOwnAsync(id);
        if (reservation is null)
            return NotFound();

        if (!reservation.CanBeChangedByUser)
        {
            TempData["Error"] = "Tej rezerwacji nie można już anulować.";
        }
        else
        {
            reservation.Status = ReservationStatus.Cancelled;
            reservation.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();
            await _notifications.ReservationCancelledByUserAsync(reservation.Id);
            TempData["Success"] = $"Rezerwacja #{reservation.Id} została anulowana.";
        }
        return RedirectToAction(nameof(Index));
    }

    private Task<Reservation?> FindOwnAsync(int id) =>
        _db.Reservations.FirstOrDefaultAsync(r => r.Id == id && r.UserId == CurrentUserId);

    private async Task FillFormAsync(ReservationFormViewModel vm)
    {
        vm.Rooms = await _db.Rooms
            .AsNoTracking()
            .Where(r => r.IsActive || r.Id == vm.RoomId)
            .OrderBy(r => r.Type).ThenBy(r => r.Name)
            .ToListAsync();
    }
}
