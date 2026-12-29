using CoSpace.Data;
using CoSpace.Infrastructure;
using CoSpace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CoSpace.Controllers.Api;

/// <summary>Źródła zdarzeń dla kalendarzy FullCalendar.</summary>
[ApiController]
[Route("api/calendar")]
[Authorize]
public class CalendarApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public CalendarApiController(ApplicationDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET /api/calendar/mine – rezerwacje zalogowanego użytkownika
    [HttpGet("mine")]
    public async Task<IEnumerable<CalendarEventDto>> Mine([FromQuery] string? start, [FromQuery] string? end)
    {
        var (from, to) = CalendarRange.Parse(start, end);
        var userId = _userManager.GetUserId(User);

        var items = await _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Where(r => r.UserId == userId && r.Status != ReservationStatus.Cancelled
                        && r.Start < to && r.End > from)
            .ToListAsync();

        return items.Select(r => new CalendarEventDto
        {
            Id = r.Id.ToString(),
            Title = $"{r.Room!.Name} · {r.Title}",
            Start = r.Start,
            End = r.End,
            Color = r.Status.CalendarColor(),
            Url = Url.Action("Details", "Reservations", new { id = r.Id }),
            ExtendedProps = new { status = r.Status.DisplayName() }
        });
    }

    // GET /api/calendar/all?roomId=2 – wszystkie rezerwacje (administrator)
    [HttpGet("all")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IEnumerable<CalendarEventDto>> All([FromQuery] string? start, [FromQuery] string? end,
        [FromQuery] int? roomId, [FromQuery] bool includeInactive = false)
    {
        var (from, to) = CalendarRange.Parse(start, end);

        var query = _db.Reservations.AsNoTracking()
            .Include(r => r.Room)
            .Include(r => r.User)
            .Where(r => r.Start < to && r.End > from);

        if (roomId.HasValue)
            query = query.Where(r => r.RoomId == roomId);
        if (!includeInactive)
            query = query.Where(r => r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Approved);

        var items = await query.ToListAsync();

        return items.Select(r => new CalendarEventDto
        {
            Id = r.Id.ToString(),
            Title = $"{r.Room!.Name}: {r.Title} ({r.User!.FullName})",
            Start = r.Start,
            End = r.End,
            Color = r.Status == ReservationStatus.Approved ? r.Room.Color : r.Status.CalendarColor(),
            Url = Url.Action("Details", "Reservations", new { area = "Admin", id = r.Id }),
            ExtendedProps = new
            {
                status = r.Status.DisplayName(),
                room = r.Room.Name,
                user = r.User.FullName,
                attendees = r.Attendees,
                price = r.TotalPrice.Money()
            }
        });
    }
}
