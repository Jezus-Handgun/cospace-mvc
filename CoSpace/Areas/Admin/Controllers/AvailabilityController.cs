using CoSpace.Data;
using CoSpace.Models;
using CoSpace.Services;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Zarządzanie terminami dostępnymi do rezerwacji.</summary>
public class AvailabilityController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public AvailabilityController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Admin/Availability?roomId=2&week=2026-12-07
    public async Task<IActionResult> Index(int? roomId, DateTime? week)
    {
        var anchor = (week ?? DateTime.Today).Date;
        var monday = anchor.AddDays(-(((int)anchor.DayOfWeek + 6) % 7));
        var sunday = monday.AddDays(7);

        var windowsQuery = _db.Availabilities.AsNoTracking()
            .Include(a => a.Room)
            .Where(a => a.Start < sunday && a.End > monday);
        if (roomId.HasValue)
            windowsQuery = windowsQuery.Where(a => a.RoomId == roomId);

        var windows = await windowsQuery.OrderBy(a => a.Start).ToListAsync();
        var reservations = await _db.Reservations.AsNoTracking()
            .Where(r => r.Start < sunday && r.End > monday
                        && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .Select(r => new { r.RoomId, r.Start, r.End })
            .ToListAsync();

        var vm = new AvailabilityListViewModel
        {
            RoomId = roomId,
            WeekStart = monday,
            Rooms = await _db.Rooms.AsNoTracking().OrderBy(r => r.Name).ToListAsync(),
            Rows = windows.Select(w =>
            {
                var inside = reservations.Where(r => r.RoomId == w.RoomId && r.Start < w.End && r.End > w.Start).ToList();
                return new AvailabilityRow
                {
                    Window = w,
                    ActiveReservations = inside.Count,
                    ReservedHours = inside.Sum(r => ((r.End < w.End ? r.End : w.End) - (r.Start > w.Start ? r.Start : w.Start)).TotalHours)
                };
            }).ToList()
        };
        return View(vm);
    }

    public async Task<IActionResult> Create(int? roomId, DateTime? date)
    {
        var vm = new AvailabilityFormViewModel { RoomId = roomId, Date = date ?? DateTime.Today };
        vm.Rooms = await RoomsAsync();
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(AvailabilityFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            var start = vm.Date!.Value.Date + vm.From!.Value.ToTimeSpan();
            var end = vm.Date!.Value.Date + vm.To!.Value.ToTimeSpan();

            if (end <= start)
                ModelState.AddModelError(nameof(vm.To), "Godzina zamknięcia musi być późniejsza niż otwarcia.");
            else if (vm.Date.Value.Date < DateTime.Today)
                ModelState.AddModelError(nameof(vm.Date), "Nie można dodawać terminów w przeszłości.");
            else if (start.Minute % ReservationRules.SlotMinutes != 0 || end.Minute % ReservationRules.SlotMinutes != 0)
                ModelState.AddModelError(nameof(vm.From), $"Godziny muszą być wielokrotnością {ReservationRules.SlotMinutes} minut.");
            else if (await _db.Availabilities.AnyAsync(a => a.RoomId == vm.RoomId && a.Start < end && start < a.End))
                ModelState.AddModelError(string.Empty, "Ten przedział nachodzi na istniejący termin tej sali.");
            else
            {
                _db.Availabilities.Add(new Availability { RoomId = vm.RoomId!.Value, Start = start, End = end });
                await _db.SaveChangesAsync();
                TempData["Success"] = "Dodano termin dostępności.";
                return RedirectToAction(nameof(Index), new { roomId = vm.RoomId, week = start.ToString("yyyy-MM-dd") });
            }
        }

        vm.Rooms = await RoomsAsync();
        return View(vm);
    }

    public async Task<IActionResult> Generate(int? roomId)
    {
        var today = DateTime.Today;
        var vm = new AvailabilityGenerateViewModel
        {
            RoomIds = roomId.HasValue ? new List<int> { roomId.Value } : new List<int>(),
            DateFrom = today,
            DateTo = today.AddDays(27),
            Days = AvailabilityGenerator.Weekdays.ToList(),
            Rooms = await RoomsAsync()
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Generate(AvailabilityGenerateViewModel vm)
    {
        if (vm.Days.Count == 0)
            ModelState.AddModelError(nameof(vm.Days), "Zaznacz co najmniej jeden dzień tygodnia.");
        if (vm.From.HasValue && vm.To.HasValue && vm.To <= vm.From)
            ModelState.AddModelError(nameof(vm.To), "Godzina zamknięcia musi być późniejsza niż otwarcia.");
        if (vm.From is { } f && f.Minute % ReservationRules.SlotMinutes != 0 || vm.To is { } t && t.Minute % ReservationRules.SlotMinutes != 0)
            ModelState.AddModelError(nameof(vm.From), $"Godziny muszą być wielokrotnością {ReservationRules.SlotMinutes} minut.");
        if (vm.DateFrom.HasValue && vm.DateTo.HasValue)
        {
            if (vm.DateTo < vm.DateFrom)
                ModelState.AddModelError(nameof(vm.DateTo), "Data końcowa musi być późniejsza niż początkowa.");
            else if ((vm.DateTo.Value - vm.DateFrom.Value).TotalDays > 180)
                ModelState.AddModelError(nameof(vm.DateTo), "Jednorazowo można wygenerować terminy na maksymalnie 180 dni.");
            if (vm.DateFrom.Value.Date < DateTime.Today)
                ModelState.AddModelError(nameof(vm.DateFrom), "Nie można dodawać terminów w przeszłości.");
        }

        if (!ModelState.IsValid)
        {
            vm.Rooms = await RoomsAsync();
            return View(vm);
        }

        var roomIds = vm.RoomIds.Count > 0
            ? vm.RoomIds
            : await _db.Rooms.Where(r => r.IsActive).Select(r => r.Id).ToListAsync();

        var from = DateOnly.FromDateTime(vm.DateFrom!.Value);
        var to = DateOnly.FromDateTime(vm.DateTo!.Value);
        var rangeStart = from.ToDateTime(TimeOnly.MinValue);
        var rangeEnd = to.ToDateTime(TimeOnly.MinValue).AddDays(1);

        var existing = await _db.Availabilities.AsNoTracking()
            .Where(a => roomIds.Contains(a.RoomId) && a.Start < rangeEnd && a.End > rangeStart)
            .Select(a => new { a.RoomId, a.Start, a.End })
            .ToListAsync();

        int created = 0, skipped = 0;
        foreach (var id in roomIds)
        {
            foreach (var w in AvailabilityGenerator.Generate(id, from, to, vm.Days, vm.From!.Value, vm.To!.Value))
            {
                if (existing.Any(e => e.RoomId == id && e.Start < w.End && w.Start < e.End))
                {
                    skipped++;
                    continue;
                }
                _db.Availabilities.Add(w);
                created++;
            }
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Utworzono {created} terminów." + (skipped > 0 ? $" Pominięto {skipped} (kolidowały z istniejącymi)." : string.Empty);
        return RedirectToAction(nameof(Index), new { roomId = roomIds.Count == 1 ? roomIds[0] : (int?)null, week = vm.DateFrom.Value.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, string? returnUrl)
    {
        var window = await _db.Availabilities.FirstOrDefaultAsync(a => a.Id == id);
        if (window is null)
            return NotFound();

        var now = DateTime.Now;
        var blocked = await _db.Reservations.AnyAsync(r => r.RoomId == window.RoomId && r.End > now
            && r.Start < window.End && r.End > window.Start
            && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved));

        if (blocked)
        {
            TempData["Error"] = "Nie można usunąć terminu, w którym są aktywne rezerwacje. Najpierw je anuluj lub odrzuć.";
        }
        else
        {
            _db.Availabilities.Remove(window);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Usunięto termin dostępności.";
        }
        return RedirectBack(returnUrl, nameof(Index));
    }

    private Task<List<Room>> RoomsAsync() =>
        _db.Rooms.AsNoTracking().OrderByDescending(r => r.IsActive).ThenBy(r => r.Name).ToListAsync();
}
