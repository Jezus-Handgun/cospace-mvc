using CoSpace.Data;
using CoSpace.Models;
using CoSpace.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers;

/// <summary>Publiczny katalog sal (usług).</summary>
public class RoomsController : Controller
{
    private readonly ApplicationDbContext _db;

    public RoomsController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET /Rooms?q=...&type=...&minCapacity=...&amenityIds=1&amenityIds=2&sort=price
    public async Task<IActionResult> Index(RoomFilterViewModel filter)
    {
        var query = _db.Rooms
            .AsNoTracking()
            .Include(r => r.Amenities)
            .Where(r => r.IsActive);

        if (!string.IsNullOrWhiteSpace(filter.Q))
        {
            var q = filter.Q.Trim().ToLower();
            query = query.Where(r => r.Name.ToLower().Contains(q)
                                     || r.Description.ToLower().Contains(q)
                                     || r.Location.ToLower().Contains(q));
        }

        if (filter.Type.HasValue)
            query = query.Where(r => r.Type == filter.Type.Value);

        if (filter.MinCapacity is > 0)
            query = query.Where(r => r.Capacity >= filter.MinCapacity.Value);

        foreach (var amenityId in filter.AmenityIds.Distinct())
        {
            var id = amenityId;
            query = query.Where(r => r.Amenities.Any(a => a.Id == id));
        }

        var rooms = await query.ToListAsync();

        // Sortowanie po stronie aplikacji (SQLite nie sortuje typu decimal).
        filter.Rooms = filter.Sort switch
        {
            "price" => rooms.OrderBy(r => r.PricePerHour).ToList(),
            "price_desc" => rooms.OrderByDescending(r => r.PricePerHour).ToList(),
            "capacity" => rooms.OrderByDescending(r => r.Capacity).ToList(),
            _ => rooms.OrderBy(r => r.Name).ToList()
        };
        filter.AllAmenities = await _db.Amenities.AsNoTracking().OrderBy(a => a.Name).ToListAsync();

        return View(filter);
    }

    public async Task<IActionResult> Details(int id)
    {
        var room = await _db.Rooms
            .AsNoTracking()
            .Include(r => r.Amenities)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (room is null || (!room.IsActive && !User.IsInRole(Roles.Admin)))
            return NotFound();

        var now = DateTime.Now;
        var vm = new RoomDetailsViewModel
        {
            Room = room,
            UpcomingReservations = await _db.Reservations.CountAsync(r => r.RoomId == id && r.Start > now
                && (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved)),
            NextFreeDay = await _db.Availabilities
                .Where(a => a.RoomId == id && a.End > now)
                .OrderBy(a => a.Start)
                .Select(a => (DateTime?)a.Start)
                .FirstOrDefaultAsync()
        };
        return View(vm);
    }
}
