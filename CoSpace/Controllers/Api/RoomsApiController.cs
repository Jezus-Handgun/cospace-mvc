using System.Globalization;
using CoSpace.Data;
using CoSpace.Infrastructure;
using CoSpace.Models;
using CoSpace.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers.Api;

/// <summary>Publiczne API sal: lista, dostępność w danym dniu (AJAX formularza), kalendarz sali.</summary>
[ApiController]
[Route("api/rooms")]
public class RoomsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationService _reservations;

    public RoomsApiController(ApplicationDbContext db, ReservationService reservations)
    {
        _db = db;
        _reservations = reservations;
    }

    // GET /api/rooms
    [HttpGet]
    public async Task<IEnumerable<RoomDto>> GetRooms()
    {
        var rooms = await _db.Rooms.AsNoTracking().Include(r => r.Amenities)
            .Where(r => r.IsActive).OrderBy(r => r.Name).ToListAsync();
        return rooms.Select(ToDto);
    }

    // GET /api/rooms/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDto>> GetRoom(int id)
    {
        var room = await _db.Rooms.AsNoTracking().Include(r => r.Amenities)
            .FirstOrDefaultAsync(r => r.Id == id && r.IsActive);
        return room is null ? NotFound() : ToDto(room);
    }

    // GET /api/rooms/3/day?date=2026-12-10&excludeReservationId=7
    [HttpGet("{id:int}/day")]
    public async Task<ActionResult<DayAvailabilityDto>> GetDay(int id, [FromQuery] string date, [FromQuery] int? excludeReservationId)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return BadRequest(new { error = "Parametr date musi mieć format RRRR-MM-DD." });

        var room = await _db.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (room is null)
            return NotFound();

        // Użytkownik może wykluczyć tylko swoją rezerwację (edycja); dla innych parametr jest ignorowany.
        if (excludeReservationId.HasValue)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var own = await _db.Reservations.AnyAsync(r => r.Id == excludeReservationId && r.UserId == userId);
            if (!own) excludeReservationId = null;
        }

        var a = await _reservations.GetDayAvailabilityAsync(id, day, excludeReservationId);
        var dayStart = day.ToDateTime(TimeOnly.MinValue);

        return new DayAvailabilityDto(
            room.Id,
            day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            room.PricePerHour,
            room.Capacity,
            ReservationRules.SlotMinutes,
            ReservationRules.MinDurationMinutes,
            ReservationRules.MaxDurationHours,
            a.Windows.Select(r => ToRange(r, dayStart)),
            a.Busy.Select(r => ToRange(r, dayStart)),
            a.Free.Select(r => ToRange(r, dayStart)));
    }

    // GET /api/rooms/3/calendar?start=...&end=...  (źródło zdarzeń FullCalendar)
    [HttpGet("{id:int}/calendar")]
    public async Task<IEnumerable<CalendarEventDto>> GetCalendar(int id, [FromQuery] string? start, [FromQuery] string? end)
    {
        var (from, to) = CalendarRange.Parse(start, end);

        var windows = await _db.Availabilities.AsNoTracking()
            .Where(a => a.RoomId == id && a.Start < to && a.End > from)
            .ToListAsync();
        var busy = await _reservations.ActiveReservations().AsNoTracking()
            .Where(r => r.RoomId == id && r.Start < to && r.End > from)
            .ToListAsync();

        var events = windows.Select(w => new CalendarEventDto
        {
            Start = w.Start,
            End = w.End,
            Display = "background",
            Color = "#bbf7d0"
        }).ToList();

        events.AddRange(busy.Select(r => new CalendarEventDto
        {
            Title = r.Status == ReservationStatus.Approved ? "Zajęte" : "Wstępnie zajęte",
            Start = r.Start,
            End = r.End,
            Color = r.Status == ReservationStatus.Approved ? "#64748b" : "#cbd5e1",
            TextColor = r.Status == ReservationStatus.Approved ? "#ffffff" : "#334155"
        }));

        return events;
    }

    private static RangeDto ToRange(TimeRange r, DateTime dayStart) =>
        new(Hm(r.Start, dayStart), Hm(r.End, dayStart), r.Hours);

    /// <summary>Godzina w formacie HH:mm; północ następnego dnia jako "24:00".</summary>
    private static string Hm(DateTime t, DateTime dayStart) =>
        t >= dayStart.AddDays(1) ? "24:00" : t.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static RoomDto ToDto(Room r) => new(r.Id, r.Name, r.Type.ToString(), r.Type.DisplayName(), r.Capacity,
        r.PricePerHour, r.PricePerHour.Money(), r.Location, r.Color, r.Amenities.Select(a => a.Name));
}

/// <summary>Parsowanie zakresu dat przekazywanego przez FullCalendar (ISO 8601).</summary>
public static class CalendarRange
{
    public static (DateTime From, DateTime To) Parse(string? start, string? end)
    {
        var from = TryParse(start) ?? DateTime.Today.AddDays(-7);
        var to = TryParse(end) ?? DateTime.Today.AddDays(35);
        if (to <= from) to = from.AddDays(7);
        if ((to - from).TotalDays > 120) to = from.AddDays(120);
        return (from, to);
    }

    private static DateTime? TryParse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        // FullCalendar wysyła np. 2026-12-07T00:00:00+01:00 – bierzemy czas lokalny "z zegara".
        if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
            return dto.DateTime;
        return null;
    }
}
