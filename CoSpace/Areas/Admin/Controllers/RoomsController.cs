using CoSpace.Data;
using CoSpace.Models;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Zarządzanie salami (usługami): CRUD.</summary>
public class RoomsController : AdminControllerBase
{
    private readonly ApplicationDbContext _db;

    public RoomsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var rooms = await _db.Rooms.AsNoTracking()
            .Include(r => r.Amenities)
            .OrderByDescending(r => r.IsActive).ThenBy(r => r.Name)
            .ToListAsync();

        // Liczba nadchodzących aktywnych rezerwacji dla każdej sali
        ViewBag.Upcoming = await _db.Reservations
            .Where(r => r.End > now && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved))
            .GroupBy(r => r.RoomId)
            .Select(g => new { RoomId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoomId, x => x.Count);

        return View(rooms);
    }

    public async Task<IActionResult> Create()
    {
        var vm = new RoomFormViewModel();
        await FillAsync(vm);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Create(RoomFormViewModel vm)
    {
        if (await _db.Rooms.AnyAsync(r => r.Name == vm.Name.Trim()))
            ModelState.AddModelError(nameof(vm.Name), "Sala o tej nazwie już istnieje.");

        if (!ModelState.IsValid)
        {
            await FillAsync(vm);
            return View(vm);
        }

        var room = new Room();
        Apply(vm, room);
        room.Amenities = await _db.Amenities.Where(a => vm.AmenityIds.Contains(a.Id)).ToListAsync();
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Dodano salę „{room.Name}”. Pamiętaj, aby dodać dla niej terminy dostępności.";
        return RedirectToAction("Generate", "Availability", new { roomId = room.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var room = await _db.Rooms.AsNoTracking().Include(r => r.Amenities).FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        var vm = new RoomFormViewModel
        {
            Id = room.Id,
            Name = room.Name,
            Description = room.Description,
            Type = room.Type,
            Capacity = room.Capacity,
            PricePerHour = room.PricePerHour,
            Location = room.Location,
            Color = room.Color,
            IsActive = room.IsActive,
            AmenityIds = room.Amenities.Select(a => a.Id).ToList()
        };
        await FillAsync(vm);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, RoomFormViewModel vm)
    {
        var room = await _db.Rooms.Include(r => r.Amenities).FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        if (await _db.Rooms.AnyAsync(r => r.Name == vm.Name.Trim() && r.Id != id))
            ModelState.AddModelError(nameof(vm.Name), "Sala o tej nazwie już istnieje.");

        if (!ModelState.IsValid)
        {
            vm.Id = id;
            await FillAsync(vm);
            return View(vm);
        }

        Apply(vm, room);
        room.Amenities.Clear();
        foreach (var amenity in await _db.Amenities.Where(a => vm.AmenityIds.Contains(a.Id)).ToListAsync())
            room.Amenities.Add(amenity);

        await _db.SaveChangesAsync();
        TempData["Success"] = $"Zapisano zmiany w sali „{room.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        room.IsActive = !room.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = room.IsActive
            ? $"Sala „{room.Name}” jest znów dostępna do rezerwacji."
            : $"Sala „{room.Name}” została ukryta. Istniejące rezerwacje pozostają bez zmian.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        ViewBag.ReservationCount = await _db.Reservations.CountAsync(r => r.RoomId == id);
        ViewBag.AvailabilityCount = await _db.Availabilities.CountAsync(a => a.RoomId == id);
        return View(room);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        if (await _db.Reservations.AnyAsync(r => r.RoomId == id))
        {
            TempData["Error"] = $"Nie można usunąć sali „{room.Name}”, bo ma historię rezerwacji. Możesz ją dezaktywować.";
            return RedirectToAction(nameof(Index));
        }

        _db.Rooms.Remove(room); // terminy dostępności usuwane kaskadowo
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Usunięto salę „{room.Name}”.";
        return RedirectToAction(nameof(Index));
    }

    private static void Apply(RoomFormViewModel vm, Room room)
    {
        room.Name = vm.Name.Trim();
        room.Description = vm.Description.Trim();
        room.Type = vm.Type;
        room.Capacity = vm.Capacity!.Value;
        room.PricePerHour = Math.Round(vm.PricePerHour!.Value, 2);
        room.Location = vm.Location.Trim();
        room.Color = vm.Color.ToLowerInvariant();
        room.IsActive = vm.IsActive;
    }

    private async Task FillAsync(RoomFormViewModel vm)
    {
        vm.AllAmenities = await _db.Amenities.AsNoTracking().OrderBy(a => a.Name).ToListAsync();
    }
}
